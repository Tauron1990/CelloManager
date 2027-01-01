// ReSharper disable All
using System.Collections.Immutable;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests;

/// <summary>Custom orders contain what the user entered and count as ordered afterwards.</summary>
public sealed class CustomOrderTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 2, 10);
    private static readonly SpoolData Matt70 = SpoolData.New("70", "Matt", 0, 4);
    private static readonly SpoolData Enough = SpoolData.New("30", "Matt", 4, 5);

    [Fact]
    public Task CustomOrderContainsExactlyTheEnteredAmounts() => WithContext(async context =>
    {
        await context.Store(Matt50, Matt70);

        PendingOrder order = await context.Orders.PlaceCustomOrder([new("50", "Matt", 1), new("100", "Glanz", 32766)]);

        await context.AssertOrder(order, "Glanz: 100 x 32766", "Matt: 50 x 1");
        Assert.Equal([Matt50, Matt70], context.Repository.SpoolItems.OrderBy(spool => spool.Name.Value));
    });

    [Fact]
    public Task CustomOrderIsPossibleWithoutAnyNeedAndMoreThanOnce() => WithContext(async context =>
    {
        PendingOrder first = await context.Orders.PlaceCustomOrder([new("50", "Matt", 3)]);
        PendingOrder second = await context.Orders.PlaceCustomOrder([new("50", "Matt", 3)]);

        Assert.NotEqual(first.Id, second.Id);
        await context.AssertOrder(first, "Matt: 50 x 3");
        await context.AssertOrder(second, "Matt: 50 x 3");
    });

    [Theory]
    [InlineData(3, 5)]
    [InlineData(4, null)]
    [InlineData(8, null)]
    [InlineData(32766, null)]
    public Task CustomAmountsCountAsOrdered(int custom, int? missing) => WithContext(async context =>
    {
        await context.Store(Matt50);

        await context.Orders.PlaceCustomOrder([new("50", "Matt", custom)]);

        Assert.Equal(missing is { } amount ? [new OrderPosition("50", "Matt", amount)] : [], await context.Orders.GetMissingPositions());
        PendingOrder? calculated = await context.Orders.PlaceOrder() is PendingOrder order ? order : null;
        Assert.Equal(missing, calculated?.Spools.Single().Spools.Single().Amount.Value);
    });

    [Fact]
    public Task FoilsWithOtherSpellingAreDifferent() => WithContext(async context =>
    {
        await context.Store(Matt50);

        PendingOrder order = await context.Orders.PlaceCustomOrder([new("50", "Matt", 8), new("50", "matt", 1), new("50 a", "Matt", 1), new("50 A", "Matt", 1)]);

        Assert.Equal(4, order.Spools.SelectMany(list => list.Spools).Select(spool => spool.SpoolId).Distinct().Count());
        Assert.Contains(order.Spools.SelectMany(list => list.Spools), spool => spool.SpoolId == Matt50.Id && spool.Amount.Value == 8);
    });

    [Fact]
    public Task MissingPositionsAreThoseOfTheCalculatedOrderAndOrderNothing() => WithContext(async context =>
    {
        await context.Store(Matt50, Matt70, Enough, SpoolData.New("90", "Glanz", 0, SpoolAmount.NotSet.Value));

        ImmutableList<OrderPosition> missing = await context.Orders.GetMissingPositions();

        Assert.Equal([new OrderPosition("50", "Matt", 8), new OrderPosition("70", "Matt", 4)], missing.OrderBy(position => position.Name.Value));
        Assert.Equal(0, await context.CountOrders());
        PendingOrder order = Assert.IsType<PendingOrder>((await context.Orders.PlaceOrder()).Value);
        await context.AssertOrder(order, "Matt: 70 x 4, 50 x 8");
        Assert.Empty(await context.Orders.GetMissingPositions());
    });

    [Fact]
    public Task DeliveryCreatesANewFoilAndRaisesAKnownOne() => WithContext(async context =>
    {
        await context.Store(Matt50);
        PendingOrder order = await context.Orders.PlaceCustomOrder([new("50", "Matt", 3), new("100", "Glanz", 2)]);

        Assert.True(await context.Orders.CompledOrder(order, false, [new(Matt50.Id, 3), new(SpoolData.CreateId("100", "Glanz"), 1)]));

        Assert.Equal(
            [SpoolData.New("100", "Glanz", 1, SpoolAmount.NotSet), Matt50 with { Amount = 5 }],
            context.Repository.SpoolItems.OrderBy(spool => spool.Name.Value));
    });

    [Fact]
    public Task RenamedFoilIsRenamedInACustomOrder() => WithContext(async context =>
    {
        await context.Store(Matt50);
        PendingOrder order = await context.Orders.PlaceCustomOrder([new("50", "Matt", 8)]);

        Assert.True(await context.Spools.UpdateSpool(Matt50, "60", "Glanz", 2, 10));

        await context.AssertOrder(order, "Glanz: 60 x 8");
        Assert.Empty(await context.Orders.GetMissingPositions());
    });

    // On the first visit the user interface calls the manager without the endpoint and its checks.
    [Theory]
    [InlineData("empty")]
    [InlineData("zero")]
    [InlineData("negative")]
    [InlineData("tooHigh")]
    [InlineData("duplicate")]
    [InlineData("noName")]
    [InlineData("noCategory")]
    public Task InvalidPositionsAreRejected(string problem) => WithContext(async context =>
    {
        OrderPosition valid = new("50", "Matt", 1);
        ImmutableList<OrderPosition> positions = problem switch
        {
            "empty" => [],
            "zero" => [valid, new("60", "Matt", 0)],
            "negative" => [valid, new("60", "Matt", SpoolAmount.NotSet)],
            "tooHigh" => [valid, new("60", "Matt", 32767)],
            "duplicate" => [valid, new("50", "Matt", 2)],
            "noName" => [valid, new(SpoolName.Empty, "Matt", 1)],
            _ => [valid, new("60", SpoolCategory.Empty, 1)],
        };

        await Assert.ThrowsAsync<ArgumentException>(() => context.Orders.PlaceCustomOrder(positions));

        Assert.Equal(0, await context.CountOrders());
    });

    [Fact]
    public Task FailedCustomOrderLeavesNothingAndCanBeRepeated() => WithContext(async context =>
    {
        await context.Execute("CREATE TRIGGER FailOrderInsert BEFORE INSERT ON Orders BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(() => context.Orders.PlaceCustomOrder([new("50", "Matt", 3)]));
        Assert.Equal(0, await context.CountOrders());

        await context.Execute("DROP TRIGGER FailOrderInsert;");

        await context.AssertOrder(await context.Orders.PlaceCustomOrder([new("50", "Matt", 3)]), "Matt: 50 x 3");
    });

    /// <summary>A delivery changes foils and orders one after the other. Reading in between would count the delivered amount twice.</summary>
    [Fact]
    public Task MissingPositionsWaitForARunningDelivery() => WithContext(async context =>
    {
        await context.Store(Matt50);
        PendingOrder order = await context.Orders.PlaceCustomOrder([new("50", "Matt", 3)]);
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim release = new();
        context.Connection.CreateFunction("pause_delivery", () =>
        {
            started.TrySetResult();
            return release.Wait(Timeout) ? 0 : throw new TimeoutException("The delivery was not released.");
        });
        await context.Execute("CREATE TRIGGER PauseDelivery BEFORE UPDATE ON Spools BEGIN SELECT pause_delivery(); END;");

        Task<bool> delivery = context.Orders.CompledOrder(order, false, [new(Matt50.Id, 1)]);
        Task<ImmutableList<OrderPosition>> reading;
        try
        {
            await started.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
            reading = context.Orders.GetMissingPositions();
        }
        finally
        {
            release.Set();
        }

        Assert.True(await delivery.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Equal([new OrderPosition("50", "Matt", 7)], await reading.WaitAsync(Timeout, TestContext.Current.CancellationToken));
    });

    private static async Task WithContext(Func<Context, Task> test)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using ServiceProvider services = new ServiceCollection()
                                              .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                              .BuildServiceProvider();
        DataOperationManager operations = new(NullLogger<DataOperationManager>.Instance, services.GetRequiredService<IServiceScopeFactory>());
        try
        {
            using SpoolRepository repository = CreateRepository(operations);
            await repository.Init();
            await test(new Context(connection, operations, repository));
        }
        finally
        {
            await operations.Shutdown();
        }
    }

    private static SpoolRepository CreateRepository(DataOperationManager operations)
        => new(new ErrorDispatcher(NullLoggerFactory.Instance), operations, NullLogger<SpoolRepository>.Instance);

    private sealed class Context(SqliteConnection connection, DataOperationManager operations, SpoolRepository repository)
    {
        public SqliteConnection Connection => connection;

        public SpoolRepository Repository => repository;

        public SpoolManager Spools { get; } = new(repository, new FixedStockHistory(), new ImportFileResolver(), NullLogger<SpoolManager>.Instance);

        public OrderManager Orders { get; } = new(repository, new FixedOrderLevels(), NullLogger<OrderManager>.Instance);

        public async Task Store(params SpoolData[] spools)
        {
            foreach (SpoolData spool in spools)
            {
                await repository.UpdateSpool(spool);
            }
        }

        /// <summary>Compares the order in the cache and in a repository reloaded from the database.</summary>
        public async Task AssertOrder(PendingOrder order, params string[] expected)
        {
            using SpoolRepository reloaded = CreateRepository(operations);
            await reloaded.Init();

            foreach (PendingOrder actual in new[] { repository.LookUpOrder(order.Id).Value, reloaded.LookUpOrder(order.Id).Value })
            {
                Assert.Equal(expected, actual.Spools.Select(Describe).Order(StringComparer.Ordinal));
                Assert.All(
                    actual.Spools.SelectMany(list => list.Spools),
                    spool => Assert.Equal(SpoolData.CreateId(spool.Name, spool.Category), spool.SpoolId));
            }
        }

        public async Task Execute(string sql)
        {
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        public async Task<long> CountOrders()
        {
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Orders";
            return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
        }

        private static string Describe(OrderedSpoolList list)
            => $"{list.Category.Value}: {string.Join(", ", list.Spools.Select(spool => $"{spool.Name.Value} x {spool.Amount.Value}"))}";
    }
}
