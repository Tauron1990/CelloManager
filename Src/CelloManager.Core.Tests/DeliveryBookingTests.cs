// ReSharper disable All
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

// ReSharper disable AccessToDisposedClosure

namespace CelloManager.Core.Tests;

public sealed class DeliveryBookingTests
{
    private static readonly SpoolData First = SpoolData.New("50", "Matt", 2, 10);
    private static readonly SpoolData Second = SpoolData.New("60", "Matt", 5, 10);
    private static readonly SpoolData Deleted = SpoolData.New("70", "Glanz", 0, 10);

    [Theory]
    [InlineData(3, 4)]
    [InlineData(1, 0)]
    [InlineData(9, 4)]
    public Task DeliveredAmountsAreBookedInsteadOfTheOrderedOnes(int first, int second) => WithOrder(
        [First, Second],
        [First, Second],
        async (manager, order) =>
        {
            Assert.True(await manager.CompledOrder(order, false, [new DeliveredSpool(Second.Id, second), new DeliveredSpool(First.Id, first)]));
            Assert.False(await manager.CompledOrder(order, false, [new DeliveredSpool(Second.Id, second), new DeliveredSpool(First.Id, first)]));
            return ([First with { Amount = 2 + first }, Second with { Amount = 5 + second }], 0);
        });

    [Fact]
    public Task DeletedSpoolIsCreatedAgainOnlyIfItWasDelivered() => WithOrder(
        [First],
        [First, Deleted],
        async (manager, order) =>
        {
            Assert.True(await manager.CompledOrder(order, false, [new DeliveredSpool(First.Id, 1), new DeliveredSpool(Deleted.Id, 0)]));
            return ([First with { Amount = 3 }], 0);
        });

    [Fact]
    public Task DeliveredDeletedSpoolIsCreatedWithTheDeliveredAmount() => WithOrder(
        [First],
        [First, Deleted],
        async (manager, order) =>
        {
            Assert.True(await manager.CompledOrder(order, false, [new DeliveredSpool(First.Id, 0), new DeliveredSpool(Deleted.Id, 2)]));
            return ([First, Deleted with { Amount = 2, NeedAmount = SpoolAmount.NotSet }], 0);
        });

    [Fact]
    public Task SkippedBookingIgnoresTheDeliveredAmounts() => WithOrder(
        [First],
        [First],
        async (manager, order) =>
        {
            Assert.True(await manager.CompledOrder(order, true, [new DeliveredSpool(First.Id, 4)]));
            return ([First], 0);
        });

    [Theory]
    [InlineData("missing")]
    [InlineData("unknown")]
    [InlineData("duplicate")]
    public Task DeliveryThatDoesNotMatchTheStoredOrderChangesNothing(string problem) => WithOrder(
        [First, Second],
        [First, Second],
        async (manager, order) =>
        {
            DeliveredSpool[] delivered = problem switch
            {
                "missing" => [new DeliveredSpool(First.Id, 1)],
                "unknown" => [new DeliveredSpool(First.Id, 1), new DeliveredSpool(Second.Id, 1), new DeliveredSpool(Deleted.Id, 1)],
                _ => [new DeliveredSpool(First.Id, 1), new DeliveredSpool(Second.Id, 1), new DeliveredSpool(First.Id, 1)],
            };

            await Assert.ThrowsAsync<ArgumentException>(() => manager.CompledOrder(order, false, [.. delivered]));
            return ([First, Second], 1);
        });

    // The callback returns the expected spools and number of open orders, which must match the cache and the reloaded database.
    private static async Task WithOrder(SpoolData[] stored, SpoolData[] ordered, Func<OrderManager, PendingOrder, Task<(SpoolData[] Spools, int Orders)>> test)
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
            foreach (SpoolData spool in stored)
            {
                await repository.UpdateSpool(spool);
            }

            PendingOrder order = PendingOrder.New(ordered, _ => 4);
            await repository.AddOrder(order);
            OrderManager manager = new(repository, new FixedOrderLevels(), NullLogger<OrderManager>.Instance);

            (SpoolData[] spools, int orders) = await test(manager, order);

            await AssertState(repository, spools, orders);
            using SpoolRepository reloaded = CreateRepository(operations);
            await reloaded.Init();
            await AssertState(reloaded, spools, orders);
        }
        finally
        {
            await operations.Shutdown();
        }
    }

    // ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
    private static async Task AssertState(SpoolRepository repository, SpoolData[] spools, int orders)
    {
        Assert.Equal(spools.OrderBy(spool => spool.Id.Value), repository.SpoolItems.OrderBy(spool => spool.Id.Value));
        using IObservableCache<PendingOrder, EntityId> openOrders = repository.Orders.AsObservableCache();
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        // The order stream is delivered on another thread, so an empty cache is only meaningful after a short wait.
        await Task.Delay(50, timeout.Token);
        while (openOrders.Count != orders)
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private static SpoolRepository CreateRepository(DataOperationManager operations)
        => new(new ErrorDispatcher(NullLoggerFactory.Instance), operations, NullLogger<SpoolRepository>.Instance);
}
