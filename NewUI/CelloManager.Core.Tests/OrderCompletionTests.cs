using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using CelloManager.Core.Data;
using CelloManager.Core.Data.Converter;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using DynamicData;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

// ReSharper disable AccessToDisposedClosure

namespace CelloManager.Core.Tests;

[SuppressMessage("ReSharper", "AccessToModifiedClosure")]
public sealed class OrderCompletionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task CompleteOrderAppliesAndAccumulatesExistingAndMissingSpools()
    {
        await using TestDatabase database = await TestDatabase.Create();
        ErrorDispatcher errorDispatcher = new(NullLoggerFactory.Instance);
        using SpoolRepository repository = new(errorDispatcher, database.Manager, NullLogger<SpoolRepository>.Instance);
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        SpoolData existingSpool = CreateSpool("1-existing", 2, 20);
        SpoolData missingSpool = CreateSpool("2-missing", 0, 8);
        await repository.UpdateSpool(existingSpool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        PendingOrder order = CreateOrder(
            CreateOrderedSpool(existingSpool, 3),
            CreateOrderedSpool(existingSpool, 4),
            CreateOrderedSpool(missingSpool, 5),
            CreateOrderedSpool(missingSpool, 6));
        await repository.AddOrder(order).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        bool completed = await repository.CompleteOrder(order, false)
                                         .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.True(completed);
        Assert.Equal((SpoolAmount)9, repository.LookUp(existingSpool.Id).Value.Amount);
        Assert.Equal(existingSpool.NeedAmount, repository.LookUp(existingSpool.Id).Value.NeedAmount);
        Assert.Equal((SpoolAmount)11, repository.LookUp(missingSpool.Id).Value.Amount);
        Assert.Equal(SpoolAmount.NotSet, repository.LookUp(missingSpool.Id).Value.NeedAmount);
        await using SpoolDataBase context = database.CreateContext();
        Assert.Empty(await context.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, await context.Spools.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CompleteOrderWithSkipApplyingDeletesOnlyTheOrder()
    {
        await using TestDatabase database = await TestDatabase.Create();
        ErrorDispatcher errorDispatcher = new(NullLoggerFactory.Instance);
        using SpoolRepository repository = new(errorDispatcher, database.Manager, NullLogger<SpoolRepository>.Instance);
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        SpoolData spool = CreateSpool("3-unchanged", 2, 12);
        await repository.UpdateSpool(spool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        PendingOrder order = CreateOrder(CreateOrderedSpool(spool, 7));
        await repository.AddOrder(order).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        bool completed = await repository.CompleteOrder(order, true)
                                         .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.True(completed);
        Assert.Equal(spool, repository.LookUp(spool.Id).Value);
        await using SpoolDataBase context = database.CreateContext();
        Assert.Empty(await context.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, await context.Spools.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal((int)spool.Amount, (await context.Spools.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken)).Amount);
    }

    [Fact]
    public async Task CompleteOrderForMissingOrderDoesNotApplyInventory()
    {
        await using TestDatabase database = await TestDatabase.Create();
        ErrorDispatcher errorDispatcher = new(NullLoggerFactory.Instance);
        using SpoolRepository repository = new(errorDispatcher, database.Manager, NullLogger<SpoolRepository>.Instance);
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        SpoolData missingSpool = CreateSpool("4-not-created", 0, 5);
        PendingOrder order = CreateOrder(CreateOrderedSpool(missingSpool, 4));

        bool completed = await repository.CompleteOrder(order, false)
                                         .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.False(completed);
        Assert.False(repository.LookUp(missingSpool.Id).HasValue);
        await using SpoolDataBase context = database.CreateContext();
        Assert.Empty(await context.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
        Assert.Empty(await context.Spools.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConcurrentCompletionAppliesAnOrderOnlyOnce()
    {
        await using TestDatabase database = await TestDatabase.Create();
        ErrorDispatcher errorDispatcher = new(NullLoggerFactory.Instance);
        using SpoolRepository repository = new(errorDispatcher, database.Manager, NullLogger<SpoolRepository>.Instance);
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        SpoolData spool = CreateSpool("5-once", 0, 10);
        PendingOrder order = CreateOrder(CreateOrderedSpool(spool, 3));
        await repository.AddOrder(order).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        bool[] results = await Task.WhenAll(
                                        repository.CompleteOrder(order, false),
                                        repository.CompleteOrder(order, false))
                                   .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);
        Assert.Equal((SpoolAmount)3, repository.LookUp(spool.Id).Value.Amount);
        await using SpoolDataBase context = database.CreateContext();
        Assert.Empty(await context.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, await context.Spools.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FailedSecondInventoryWriteRollsBackAndCanBeRetried()
    {
        await using TestDatabase database = await TestDatabase.Create();
        ErrorDispatcher errorDispatcher = new(NullLoggerFactory.Instance);
        using SpoolRepository repository = new(errorDispatcher, database.Manager, NullLogger<SpoolRepository>.Instance);
        using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
        using IObservableCache<PendingOrder, EntityId> observedOrders = repository.Orders.AsObservableCache();
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        SpoolData firstSpool = CreateSpool("6-first", 2, 20);
        SpoolData secondSpool = CreateSpool("7-second", 5, 20);
        SpoolData competingSpool = CreateSpool("8-competing", 1, 12);
        await repository.UpdateSpool(firstSpool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await repository.UpdateSpool(secondSpool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await repository.UpdateSpool(competingSpool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        PendingOrder order = CreateOrder(CreateOrderedSpool(firstSpool, 4), CreateOrderedSpool(secondSpool, 3));
        await repository.AddOrder(order).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await WaitUntil(() => observedOrders.Lookup(order.Id).HasValue);

        var updateAttempts = 0;
        var failSecondUpdate = 1;
        ConcurrentQueue<string> updatedIds = new();
        TaskCompletionSource firstUpdateStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseFirstUpdate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        database.Connection.CreateFunction<string, int>(
            "track_spool_update",
            id =>
            {
                updatedIds.Enqueue(id);
                int attempt = Interlocked.Increment(ref updateAttempts);
                if(attempt == 1)
                {
                    firstUpdateStarted.TrySetResult();
                    releaseFirstUpdate.Task.GetAwaiter().GetResult();
                }

                if(attempt == 2 && Volatile.Read(ref failSecondUpdate) != 0)
                {
                    throw new InvalidOperationException("Injected failure on the second spool update");
                }

                return 0;
            });
        await using (SpoolDataBase context = database.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER FailSecondSpoolUpdate BEFORE UPDATE ON Spools BEGIN SELECT track_spool_update(NEW.Id); END;",
                TestContext.Current.CancellationToken);
        }

        Task completion = orderManager.CompledOrder(order, false)
                                      .WaitAsync(Timeout, TestContext.Current.CancellationToken);
        Task? competingWrite;
        try
        {
            await firstUpdateStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
            TaskCompletionSource<Task> competingWriteSubmitted = new(TaskCreationOptions.RunContinuationsAsynchronously);
            competingWrite = Task.Run(async () =>
                                      {
                                          Task update = repository.UpdateSpool(competingSpool with { Amount = 9 });
                                          competingWriteSubmitted.TrySetResult(update);
                                          await update.WaitAsync(Timeout, TestContext.Current.CancellationToken);
                                      }, TestContext.Current.CancellationToken);
            Task queuedUpdate = await competingWriteSubmitted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
            Assert.False(queuedUpdate.IsCompleted);
            releaseFirstUpdate.TrySetResult();

            await Assert.ThrowsAnyAsync<Exception>(async () => await completion);
            await competingWrite.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        }
        finally
        {
            releaseFirstUpdate.TrySetResult();
        }

        Assert.Equal(3, Volatile.Read(ref updateAttempts));
        Assert.Equal(2, updatedIds.Take(2).Count());
        Assert.Contains(firstSpool.Id.ToString(), updatedIds.Take(2));
        Assert.Contains(secondSpool.Id.ToString(), updatedIds.Take(2));
        Assert.Equal(firstSpool.Amount, repository.LookUp(firstSpool.Id).Value.Amount);
        Assert.Equal(secondSpool.Amount, repository.LookUp(secondSpool.Id).Value.Amount);
        Assert.Equal((SpoolAmount)9, repository.LookUp(competingSpool.Id).Value.Amount);
        Assert.True(observedOrders.Lookup(order.Id).HasValue);

        await using (SpoolDataBase context = database.CreateContext())
        {
            PendingOrderDb persistedOrder = await context.Orders.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
            Dictionary<string, int> persistedAmounts = await context.Spools.AsNoTracking()
                                                                    .ToDictionaryAsync(spool => spool.Id, spool => spool.Amount, TestContext.Current.CancellationToken);
            Assert.Equal(order.Id.ToString(), persistedOrder.Id);
            Assert.Equal((int)firstSpool.Amount, persistedAmounts[firstSpool.Id.ToString()]);
            Assert.Equal((int)secondSpool.Amount, persistedAmounts[secondSpool.Id.ToString()]);
            Assert.Equal(9, persistedAmounts[competingSpool.Id.ToString()]);
        }

        Volatile.Write(ref failSecondUpdate, 0);
        await orderManager.CompledOrder(order, false)
                          .WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await WaitUntil(() => !observedOrders.Lookup(order.Id).HasValue);

        Assert.Equal((SpoolAmount)6, repository.LookUp(firstSpool.Id).Value.Amount);
        Assert.Equal((SpoolAmount)8, repository.LookUp(secondSpool.Id).Value.Amount);
        Assert.Equal(5, Volatile.Read(ref updateAttempts));
        Assert.False(await repository.CompleteOrder(order, false)
                                     .WaitAsync(Timeout, TestContext.Current.CancellationToken));
        await using SpoolDataBase reloadedContext = database.CreateContext();
        Assert.Empty(await reloadedContext.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
        Dictionary<string, int> reloadedAmounts = await reloadedContext.Spools.AsNoTracking()
                                                                       .ToDictionaryAsync(spool => spool.Id, spool => spool.Amount, TestContext.Current.CancellationToken);
        Assert.Equal(6, reloadedAmounts[firstSpool.Id.ToString()]);
        Assert.Equal(8, reloadedAmounts[secondSpool.Id.ToString()]);
        Assert.Equal(9, reloadedAmounts[competingSpool.Id.ToString()]);
    }

    [Fact]
    public async Task ConcurrentPlaceOrderCreatesOnlyOneOrder()
    {
        await using TestDatabase database = await TestDatabase.Create();
        using SpoolRepository repository = CreateRepository(database);
        using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
        await InitWithSpool(repository, orderManager, CreateSpool("9-parallel", 0, 10));

        TaskCompletionSource start = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool>[] calls =
        [
            .. Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
                                                           {
                                                               await start.Task;
                                                               return await orderManager.PlaceOrder();
                                                           })),
        ];
        start.TrySetResult();
        bool[] results = await Task.WhenAll(calls).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.Single(results, result => result);
        Assert.Equal(new[] { 10 }, await ReadOrderedAmounts(database));
    }

    [Fact]
    public async Task RepeatedPlaceOrderDoesNotDuplicateOrder()
    {
        await using TestDatabase database = await TestDatabase.Create();
        using SpoolRepository repository = CreateRepository(database);
        using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
        await InitWithSpool(repository, orderManager, CreateSpool("10-repeated", 0, 10));

        bool first = await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken);
        bool second = await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(new[] { 10 }, await ReadOrderedAmounts(database));
    }

    [Fact]
    public async Task PlaceOrderOrdersOnlyAdditionalNeed()
    {
        await using TestDatabase database = await TestDatabase.Create();
        using SpoolRepository repository = CreateRepository(database);
        using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
        SpoolData spool = CreateSpool("11-additional", 0, 10);
        await InitWithSpool(repository, orderManager, spool);

        Assert.True(await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));
        await repository.UpdateSpool(spool with { NeedAmount = 25 })
                        .WaitAsync(Timeout, TestContext.Current.CancellationToken);
        Assert.True(await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));

        Assert.Equal(new[] { 10, 15 }, await ReadOrderedAmounts(database));
    }

    [Fact]
    public async Task FailedPlaceOrderCanBeRetried()
    {
        await using TestDatabase database = await TestDatabase.Create();
        using SpoolRepository repository = CreateRepository(database);
        using OrderManager orderManager = new(repository, NullLogger<OrderManager>.Instance);
        await InitWithSpool(repository, orderManager, CreateSpool("12-retry", 0, 10));
        await ExecuteSql(database, "CREATE TRIGGER FailOrderInsert BEFORE INSERT ON Orders BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

        await Assert.ThrowsAsync<DbUpdateException>(
            () => orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Empty(await ReadOrderedAmounts(database));

        await ExecuteSql(database, "DROP TRIGGER FailOrderInsert;");
        Assert.True(await orderManager.PlaceOrder().WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Equal(new[] { 10 }, await ReadOrderedAmounts(database));
    }

    private static SpoolData CreateSpool(string name, int amount, int needAmount)
        => SpoolData.New(name, "PLA", amount, needAmount);

    private static OrderedSpool CreateOrderedSpool(SpoolData spool, int amount)
        => new(spool.Id, spool.Category, spool.Name, amount);

    private static PendingOrder CreateOrder(params OrderedSpool[] spools)
        => new(
            EntityId.CreateNew(),
            [new OrderedSpoolList(spools[0].Category, [.. spools])],
            DateTimeOffset.UtcNow);

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + Timeout;
        while (!condition())
        {
            TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
            if(DateTime.UtcNow >= deadline)
            {
                throw new TimeoutException("The observable order cache did not reach the expected state");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
        }
    }

    private static SpoolRepository CreateRepository(TestDatabase database)
        => new(new ErrorDispatcher(NullLoggerFactory.Instance), database.Manager, NullLogger<SpoolRepository>.Instance);

    private static async Task InitWithSpool(SpoolRepository repository, OrderManager orderManager, SpoolData spool)
    {
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);
        using IObservableCache<SpoolData, EntityId> observedSpools = repository.Spools.AsObservableCache();
        await repository.UpdateSpool(spool).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await WaitUntil(() => observedSpools.Lookup(spool.Id).HasValue);

        // The manager has its own asynchronous copy of the spools.
        DateTime deadline = DateTime.UtcNow + Timeout;
        while ((await orderManager.GetAll()).Spools.IsEmpty)
        {
            Assert.True(DateTime.UtcNow < deadline, "The order manager did not observe the spool");
            await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
        }
    }

    private static async Task<int[]> ReadOrderedAmounts(TestDatabase database)
    {
        await using SpoolDataBase context = database.CreateContext();
        List<PendingOrderDb> orders = await context.Orders.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
        return [.. orders.Select(order => order.FromDatabase().Spools.SelectMany(list => list.Spools).Sum(spool => spool.Amount)).Order()];
    }

    private static async Task ExecuteSql(TestDatabase database, string sql)
    {
        await using SpoolDataBase context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly ServiceProvider _services;

        private TestDatabase(SqliteConnection connection, ServiceProvider services)
        {
            Connection = connection;
            _services = services;
            Manager = new DataOperationManager(
                NullLogger<DataOperationManager>.Instance,
                services.GetRequiredService<IServiceScopeFactory>());
        }

        public DataOperationManager Manager { get; }

        public SqliteConnection Connection { get; }

        public async ValueTask DisposeAsync()
        {
            await Manager.Shutdown().WaitAsync(Timeout, TestContext.Current.CancellationToken);
            await _services.DisposeAsync();
            await Connection.DisposeAsync();
        }

        public SpoolDataBase CreateContext()
        {
            DbContextOptions<SpoolDataBase> options = new DbContextOptionsBuilder<SpoolDataBase>()
                                                     .UseSqlite(Connection)
                                                     .Options;
            return new SpoolDataBase(options);
        }

        public static async Task<TestDatabase> Create()
        {
            SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync();
            ServiceProvider services = new ServiceCollection()
                                      .AddLogging()
                                      .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                      .BuildServiceProvider();

            try
            {
                return new TestDatabase(connection, services);
            }
            catch
            {
                await services.DisposeAsync();
                await connection.DisposeAsync();
                throw;
            }
        }
    }
}