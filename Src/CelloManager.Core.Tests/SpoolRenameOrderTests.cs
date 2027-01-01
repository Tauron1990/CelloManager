// ReSharper disable All
using System.Collections.Immutable;
using CelloManager.Core.Data;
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

namespace CelloManager.Core.Tests;

/// <summary>Open orders follow a renamed spool. Every check covers the cache and a repository reloaded from the database.</summary>
public sealed class SpoolRenameOrderTests
{
    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 0, 5);
    private static readonly SpoolData Matt70 = SpoolData.New("70", "Matt", 0, 3);

    [Fact]
    public Task RenamedSpoolIsRenamedInEveryOpenOrder() => WithContext(async context =>
    {
        PendingOrder first = await context.PlaceOrder(Matt50, Matt70);
        await context.Repository.UpdateSpool(Matt50 with { NeedAmount = 15 });
        PendingOrder second = await context.PlaceOrder();

        Assert.True(await context.Spools.UpdateSpool(Matt50, "60", "Matt", 0, 15));

        await context.AssertOrder(first, "Matt: 70 x 3, 60 x 5");
        await context.AssertOrder(second, "Matt: 60 x 10");
    });

    [Fact]
    public Task RenamedSpoolIsNotOrderedAgain() => WithContext(async context =>
    {
        await context.PlaceOrder(Matt50);

        Assert.True(await context.Spools.UpdateSpool(Matt50, "60", "Matt", 0, 5));

        Assert.False(await context.Orders.PlaceOrder() is PendingOrder);
    });

    [Fact]
    public Task DeliveryIsBookedOnTheRenamedSpool() => WithContext(async context =>
    {
        PendingOrder order = await context.PlaceOrder(Matt50);
        Assert.True(await context.Spools.UpdateSpool(Matt50, "60", "Glanz", 1, 5));
        SpoolData renamed = SpoolData.New("60", "Glanz", 1, 5);

        Assert.True(await context.Orders.CompledOrder(context.Repository.LookUpOrder(order.Id).Value, false, [new DeliveredSpool(renamed.Id, 4)]));

        Assert.Equal([renamed with { Amount = 5 }], context.Repository.SpoolItems);
    });

    [Fact]
    public Task ChangedCategoryMovesThePositionToItsGroup() => WithContext(async context =>
    {
        PendingOrder order = await context.PlaceOrder(Matt50, Matt70, SpoolData.New("30", "Glanz", 0, 2));

        Assert.True(await context.Spools.UpdateSpool(Matt50, "50", "Glanz", 0, 5));

        await context.AssertOrder(order, "Glanz: 50 x 5, 30 x 2", "Matt: 70 x 3");
    });

    [Fact]
    public Task RenamingToAnotherOrderedNameMergesThePositions() => WithContext(async context =>
    {
        PendingOrder order = await context.PlaceOrder(Matt50, Matt70);
        Assert.True(await context.Spools.Delete(Matt70.Id));

        Assert.True(await context.Spools.UpdateSpool(Matt50, "70", "Matt", 0, 5));

        await context.AssertOrder(order, "Matt: 70 x 8");
    });

    [Fact]
    public Task RejectedRenameAndPlainUpdateKeepTheOrder() => WithContext(async context =>
    {
        PendingOrder order = await context.PlaceOrder(Matt50, Matt70);

        Assert.False(await context.Spools.UpdateSpool(Matt50, "70", "Matt", 0, 5));
        Assert.True(await context.Spools.UpdateSpool(Matt50, "50", "Matt", 2, 5));

        await context.AssertOrder(order, "Matt: 70 x 3, 50 x 5");
    });

    [Fact]
    public Task FailedOrderUpdateKeepsSpoolAndOrder() => WithContext(async context =>
    {
        PendingOrder order = await context.PlaceOrder(Matt50);
        await context.Execute("CREATE TRIGGER FailOrderUpdate BEFORE UPDATE ON Orders BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

        await Assert.ThrowsAsync<DbUpdateException>(() => context.Spools.UpdateSpool(Matt50, "60", "Matt", 0, 5));

        await context.AssertOrder(order, "Matt: 50 x 5");
        Assert.Equal([Matt50], context.Repository.SpoolItems);

        await context.Execute("DROP TRIGGER FailOrderUpdate;");
        Assert.True(await context.Spools.UpdateSpool(Matt50, "60", "Matt", 0, 5));
        await context.AssertOrder(order, "Matt: 60 x 5");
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
            Context context = new(connection, operations, repository);

            await test(context);

            using SpoolRepository reloaded = CreateRepository(operations);
            await reloaded.Init();
            Assert.Equal(repository.SpoolItems.OrderBy(spool => spool.Id), reloaded.SpoolItems.OrderBy(spool => spool.Id));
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
        public SpoolRepository Repository => repository;

        public SpoolManager Spools { get; } = new(repository, new FixedStockHistory(), new ImportFileResolver(), NullLogger<SpoolManager>.Instance);

        public OrderManager Orders { get; } = new(repository, new FixedOrderLevels(), NullLogger<OrderManager>.Instance);

        public async Task<PendingOrder> PlaceOrder(params SpoolData[] spools)
        {
            foreach (SpoolData spool in spools)
            {
                await repository.UpdateSpool(spool);
            }

            return await Orders.PlaceOrder() is PendingOrder order ? order : throw new InvalidOperationException("Nothing was ordered.");
        }

        public async Task AssertOrder(PendingOrder order, params string[] expected)
        {
            using SpoolRepository reloaded = CreateRepository(operations);
            await reloaded.Init();

            foreach (PendingOrder actual in new[] { repository.LookUpOrder(order.Id).Value, reloaded.LookUpOrder(order.Id).Value })
            {
                Assert.Equal(order.Time, actual.Time);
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

        private static string Describe(OrderedSpoolList list)
            => $"{list.Category.Value}: {string.Join(", ", list.Spools.Select(spool => $"{spool.Name.Value} x {spool.Amount.Value}"))}";
    }
}
