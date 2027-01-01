// ReSharper disable All

using System.Reactive.Linq;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Xunit;
using static ColloManager.Services.Logic.Foil.StockHistory.StockMovementKind;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>Pages and filters over the whole history, and the announcement of new movements.</summary>
public sealed class StockHistoryQueryTests
{
    [Fact]
    public async Task PagesContainEveryMovementOnceInSpiteOfNewOnes()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 200);
        await Withdraw(fixture, foil, 119);

        StockMovementPage first = await fixture.History.GetMovements(new StockMovementQuery());
        await Withdraw(fixture, foil, 5);
        StockMovementPage second = await fixture.History.GetMovements(new StockMovementQuery(Before: first.Movements[^1].Number));
        StockMovementPage third = await fixture.History.GetMovements(new StockMovementQuery(Before: second.Movements[^1].Number));

        Assert.Equal([(50, true), (50, true), (20, false)], new[] { first, second, third }.Select(page => (page.Movements.Count, page.HasOlder)));
        Assert.Equal(Enumerable.Range(81, 120), first.Movements.Concat(second.Movements).Concat(third.Movements).Select(movement => movement.Stock));
    }

    [Fact]
    public async Task ExactlyOnePageHasNothingOlder()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        await Withdraw(fixture, await fixture.AddFoil("50", "Matt", 200), 49);

        StockMovementPage page = await fixture.History.GetMovements(new StockMovementQuery());

        Assert.Equal((50, false), (page.Movements.Count, page.HasOlder));
    }

    [Fact]
    public async Task RefreshReturnsEverythingSinceTheGivenMovement()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 200);
        await Withdraw(fixture, foil, 60);
        StockMovement[] all = await fixture.GetMovements();

        StockMovementPage loaded = await fixture.History.GetMovements(new StockMovementQuery(From: all[^2].Number));
        StockMovementPage complete = await fixture.History.GetMovements(new StockMovementQuery(From: all[^1].Number));

        Assert.Equal((all[..^1], true), ([.. loaded.Movements], loaded.HasOlder), new PageComparer());
        Assert.Equal((all, false), ([.. complete.Movements], complete.HasOlder), new PageComparer());
    }

    [Fact]
    public async Task FiltersWorkTogetherOnTheWholeHistory()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData matt = await fixture.AddFoil("50", "Matt", 200);
        SpoolData gloss = await fixture.AddFoil("50", "Glanz", 200);
        await fixture.Spools.RunIncrement(matt);
        await fixture.Spools.RunDecrement(matt);
        await Withdraw(fixture, matt, 2);
        await fixture.Spools.RunIncrement(matt);
        await fixture.Spools.RunReturn(matt);
        await Withdraw(fixture, gloss, 60);

        async Task<StockMovementKind[]> Kinds(SpoolData? foil, StockMovementGroup? group)
            => [.. (await fixture.History.GetMovements(new StockMovementQuery(foil?.Id, group))).Movements.Select(movement => movement.Kind)];

        Assert.Equal([Return, ReversedWithdrawal, Withdrawal, Withdrawal], await Kinds(matt, StockMovementGroup.Consumption));
        Assert.Equal([ReversedReceipt, Receipt], await Kinds(null, StockMovementGroup.Receipts));
        Assert.Equal([InitialStock, InitialStock], await Kinds(null, StockMovementGroup.Corrections));
        Assert.Equal(7, (await Kinds(matt, null)).Length);
        Assert.Equal(50, (await Kinds(null, StockMovementGroup.Consumption)).Length);
        Assert.Empty(await Kinds(gloss, StockMovementGroup.Receipts));
    }

    [Fact]
    public async Task EveryMovementChangesTheAnnouncedFoil()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 9);
        Assert.NotNull(await fixture.WaitForFoil(foil, state => state is not null));

        foreach (Func<Task> booking in new Func<Task>[]
                 {
                     () => fixture.Spools.RunIncrement(foil),
                     () => fixture.Spools.RunDecrement(foil),
                     () => fixture.Spools.CorrectStock([new(foil.Id, 1, 9)]),
                     () => fixture.Spools.Delete(foil.Id),
                 })
        {
            long last = (await fixture.WaitForFoil(foil, state => state is not null))!.LastMovement;
            await booking();
            StockMovement newest = (await fixture.GetMovements())[0];
            Assert.True(newest.Number > last);
            await fixture.WaitForFoil(foil, state => state?.LastMovement == newest.Number);
        }
    }

    private static async Task Withdraw(StockHistoryFixture fixture, SpoolData foil, int count)
    {
        for (var number = 0; number < count; number++)
        {
            await fixture.Spools.RunDecrement(foil);
        }
    }

    private sealed class PageComparer : IEqualityComparer<(StockMovement[] Movements, bool HasOlder)>
    {
        public bool Equals((StockMovement[] Movements, bool HasOlder) x, (StockMovement[] Movements, bool HasOlder) y)
            => x.HasOlder == y.HasOlder && x.Movements.SequenceEqual(y.Movements);

        public int GetHashCode((StockMovement[] Movements, bool HasOlder) page) => page.Movements.Length;
    }
}
