// ReSharper disable All

using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using Xunit;
using static ColloManager.Services.Logic.Foil.StockHistory.StockMovementKind;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>Booking of counted amounts.</summary>
public sealed class StockCorrectionTests
{
    [Fact]
    public async Task OnlyTheDifferenceToTheShownStockIsBooked()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData changed = await fixture.AddFoil("50", "Matt", 8);
        SpoolData second = await fixture.AddFoil("60", "Glanz", 1);
        SpoolData same = await fixture.AddFoil("70", "Matt", 4);
        await fixture.Spools.RunDecrement(changed);

        Assert.True(await fixture.Spools.CorrectStock([new(changed.Id, 5, 8), new(second.Id, 3, 1), new(same.Id, 4, 4)]));

        await fixture.AssertMovements(changed, (InitialStock, 8, 8), (Withdrawal, -1, 7), (Correction, -3, 4));
        await fixture.AssertMovements(second, (InitialStock, 1, 1), (Correction, 2, 3));
        await fixture.AssertMovements(same, (InitialStock, 4, 4));
        Assert.Equal((4, 5), (fixture.GetStock(changed), fixture.Get("50", "Matt").NeedAmount.Value));
        await fixture.AssertSums();
    }

    [Theory]
    [InlineData(1, 0, 5, 0, -1)]
    [InlineData(0, 0, 5, 0, 0)]
    [InlineData(32760, 32766, 1, 32766, 6)]
    public async Task ResultStaysWithinTheLimits(int stock, int counted, int shown, int expected, int recorded)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", stock);

        Assert.True(await fixture.Spools.CorrectStock([new(foil.Id, counted, shown)]));

        Assert.Equal(expected, fixture.GetStock(foil));
        StockMovement newest = (await fixture.GetMovements())[0];
        Assert.Equal(recorded == 0 ? (InitialStock, stock) : (Correction, recorded), (newest.Kind, newest.Amount));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task MissingFoilPreventsTheWholeBooking()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData kept = await fixture.AddFoil("50", "Matt", 3);
        SpoolData deleted = await fixture.AddFoil("60", "Matt", 3);
        await fixture.Spools.Delete(deleted.Id);

        Assert.False(await fixture.Spools.CorrectStock([new(kept.Id, 1, 3), new(deleted.Id, 1, 3)]));

        Assert.Equal(3, fixture.GetStock(kept));
        await fixture.AssertMovements(kept, (InitialStock, 3, 3));
    }

    [Fact]
    public async Task FailureOfOneCorrectionPreventsAll()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData first = await fixture.AddFoil("50", "Matt", 3);
        SpoolData second = await fixture.AddFoil("60", "Matt", 3);
        await fixture.Execute("CREATE TRIGGER Fail BEFORE INSERT ON StockMovements WHEN NEW.Name = '60' BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Spools.CorrectStock([new(first.Id, 1, 3), new(second.Id, 1, 3)]));

        Assert.All([first, second], foil => Assert.Equal(3, fixture.GetStock(foil)));
        await fixture.AssertSums();
        Assert.All([first, second], foil => Assert.Equal(3, fixture.GetStock(foil)));
        Assert.Equal(2, (await fixture.GetMovements()).Length);
    }

    // On the first visit the user interface calls the manager without the endpoint and its checks.
    [Theory]
    [InlineData("empty")]
    [InlineData("duplicate")]
    [InlineData("uncounted")]
    public async Task InvalidRequestIsRejected(string problem)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        StockCorrection[] corrections = problem switch
        {
            "empty" => [],
            "duplicate" => [new(foil.Id, 1, 3), new(foil.Id, 2, 3)],
            _ => [new(foil.Id, SpoolAmount.NotSet, 3)],
        };

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Spools.CorrectStock([.. corrections]));

        Assert.Equal(3, fixture.GetStock(foil));
    }

    [Fact]
    public async Task CorrectionAndParallelBookingsKeepEachOther()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 50);

        await Task.WhenAll([Task.Run(() => fixture.Spools.CorrectStock([new(foil.Id, 45, 50)])), .. Enumerable.Range(0, 10).Select(_ => Task.Run(() => fixture.Spools.RunDecrement(foil)))])
                  .WaitAsync(StockHistoryFixture.Limit, TestContext.Current.CancellationToken);

        Assert.Equal(35, fixture.GetStock(foil));
        await fixture.AssertSums();
    }
}
