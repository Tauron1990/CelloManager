// ReSharper disable All

using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using Xunit;
using static ColloManager.Services.Logic.Foil.StockHistory.StockMovementKind;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>Opposite bookings within the configured time, and returns.</summary>
public sealed class StockUndoTests
{
    [Theory]
    [InlineData(5, 300, true)]
    [InlineData(5, 301, false)]
    [InlineData(60, 3600, true)]
    [InlineData(0, 0, false)]
    public async Task OppositeBookingWithinTheTimeIsAReversal(int minutes, int seconds, bool isReversal)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        Assert.Null(await fixture.History.SaveSettings(new UndoSettings(minutes)));
        SpoolData taken = await fixture.AddFoil("50", "Matt", 3);
        SpoolData added = await fixture.AddFoil("60", "Matt", 3);
        await fixture.Spools.RunDecrement(taken);
        await fixture.Spools.RunIncrement(added);
        fixture.Clock.Now += TimeSpan.FromSeconds(seconds);

        await fixture.Spools.RunIncrement(taken);
        await fixture.Spools.RunDecrement(added);

        await fixture.AssertMovements(taken, (InitialStock, 3, 3), (Withdrawal, -1, 2), (isReversal ? ReversedWithdrawal : Receipt, 1, 3));
        await fixture.AssertMovements(added, (InitialStock, 3, 3), (Receipt, 1, 4), (isReversal ? ReversedReceipt : Withdrawal, -1, 3));
        await fixture.AssertConsumption(taken, isReversal ? 0 : 1);
        await fixture.AssertConsumption(added, isReversal ? 0 : 1);
    }

    [Fact]
    public async Task EveryBookingIsTakenBackOnceStartingWithTheLatest()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        SpoolData other = await fixture.AddFoil("50", "Glanz", 3);
        await fixture.Spools.RunDecrement(foil);
        fixture.Clock.Now += TimeSpan.FromMinutes(4);
        await fixture.Spools.RunDecrement(foil);
        fixture.Clock.Now += TimeSpan.FromMinutes(4);

        await fixture.Spools.RunIncrement(other);
        await fixture.Spools.RunIncrement(foil);
        // The first withdrawal is eight minutes old, and a reversal cannot be taken back itself.
        await fixture.Spools.RunIncrement(foil);
        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.RunDecrement(foil);

        await fixture.AssertMovements(
            foil,
            (InitialStock, 3, 3), (Withdrawal, -1, 2), (Withdrawal, -1, 1),
            (ReversedWithdrawal, 1, 2), (Receipt, 1, 3), (ReversedReceipt, -1, 2), (Withdrawal, -1, 1));
        await fixture.AssertMovements(other, (InitialStock, 3, 3), (Receipt, 1, 4));
        await fixture.AssertConsumption(foil, 2);
        Assert.Equal(1, await fixture.Count("SELECT COUNT(*) FROM StockMovements AS r JOIN StockMovements AS o ON r.Reverses = o.Number WHERE r.Kind = 3 AND o.Kind = 1 AND o.Stock = 1"));
        Assert.Equal(1, await fixture.Count("SELECT COUNT(*) FROM StockMovements AS r JOIN StockMovements AS o ON r.Reverses = o.Number WHERE r.Kind = 4 AND o.Kind = 2"));
    }

    [Fact]
    public async Task ReversalSurvivesARestart()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);

        await fixture.Restart();
        await fixture.Spools.RunIncrement(foil);
        await fixture.Restart();
        await fixture.Spools.RunIncrement(foil);

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (ReversedWithdrawal, 1, 3), (Receipt, 1, 4));
    }

    [Fact]
    public async Task ChangedTimeAppliesToTheNextBookingOnly()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.RunIncrement(foil);
        await fixture.Spools.RunDecrement(foil);

        Assert.Null(await fixture.History.SaveSettings(new UndoSettings(0)));
        await fixture.Spools.RunIncrement(foil);

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (ReversedWithdrawal, 1, 3), (Withdrawal, -1, 2), (Receipt, 1, 3));
    }

    [Fact]
    public async Task ReturnedWithdrawalIsNotTakenBackAgain()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.RunReturn(foil);

        await fixture.Spools.RunIncrement(foil);

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (Return, 1, 3), (Receipt, 1, 4));
        await fixture.AssertConsumption(foil, 0);
    }

    [Fact]
    public async Task ReturnReducesTheConsumptionLongAfterTheWithdrawal()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunReturn(foil);
        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.RunDecrement(foil);
        await fixture.AssertConsumption(foil, 2);
        fixture.Clock.Now += TimeSpan.FromDays(30);
        await fixture.Restart();

        await fixture.Spools.RunReturn(foil);
        await fixture.AssertConsumption(foil, 1);
        // A return by mistake is balanced by a withdrawal and not taken back.
        await fixture.Spools.RunDecrement(foil);

        await fixture.AssertConsumption(foil, 2);
        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (Withdrawal, -1, 1), (Return, 1, 2), (Withdrawal, -1, 1));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task OnlyWithdrawalsReversalsAndReturnsCountAsConsumption()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 9);
        await fixture.Spools.RunDecrement(foil);
        Assert.True(await fixture.Spools.CorrectStock([new(foil.Id, 2, 8)]));
        Assert.Null(await fixture.Spools.ImportFromJson("""[{"Name":"50","Category":"Matt","Amount":1,"NeedAmount":5}]"""));

        Assert.True(await fixture.Spools.Delete(foil.Id));

        await fixture.WaitForFoil(foil, state => state is { Consumption: 1, IsDeleted: true });
        await fixture.Restart();
        await fixture.WaitForFoil(foil, state => state is { Consumption: 1, IsDeleted: true, Name.Value: "50", Category.Value: "Matt" });
    }

    [Fact]
    public async Task ParallelReturnsNeverExceedTheConsumption()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => fixture.Spools.RunReturn(foil))))
                  .WaitAsync(StockHistoryFixture.Limit, TestContext.Current.CancellationToken);

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (Return, 1, 3));
    }

    [Fact]
    public async Task ReturnRespectsTheHighestStockAndMissingFoils()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 1001);
        await fixture.Spools.RunDecrement(foil);

        await fixture.Spools.RunReturn(foil);
        await fixture.Spools.RunReturn(SpoolData.New("99", "Matt", 1, 1));

        Assert.Equal(1000, fixture.GetStock(foil));
        Assert.Equal(2, (await fixture.GetMovements()).Length);
    }

    [Fact]
    public async Task ClockSetBackKeepsTheOrderAndDoesNotExtendTheTime()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        fixture.Clock.Now -= TimeSpan.FromHours(1);

        await fixture.Spools.RunIncrement(foil);
        await fixture.Spools.RunDecrement(foil);

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (Receipt, 1, 3), (ReversedReceipt, -1, 2));
        await fixture.Restart();
        await fixture.AssertConsumption(foil, 1);
    }

    [Fact]
    public async Task SlightlyCorrectedClockStillAllowsAReversal()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        fixture.Clock.Now -= TimeSpan.FromSeconds(2);

        await fixture.Spools.RunIncrement(foil);

        await fixture.AssertConsumption(foil, 0);
    }
}
