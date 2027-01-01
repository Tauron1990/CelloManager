// ReSharper disable All

using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using Xunit;
using static ColloManager.Services.Logic.Foil.StockHistory.StockMovementKind;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>The history follows the foil to a new name and outlives its deletion.</summary>
public sealed class StockHistoryRenameTests
{
    [Fact]
    public async Task WholeHistoryMovesToTheNewNameAndChangedAmountIsACorrection()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData old = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(old);

        Assert.True(await fixture.Spools.UpdateSpool(old with { Amount = 2 }, "55", "Glanz", 6, 5));

        SpoolData renamed = fixture.Get("55", "Glanz");
        await fixture.AssertMovements(old);
        await fixture.AssertMovements(renamed, (InitialStock, 3, 3), (Withdrawal, -1, 2), (Correction, 4, 6));
        Assert.All(await fixture.GetMovements(), movement => Assert.Equal(("55", "Glanz"), (movement.Name.Value, movement.Category.Value)));
        await fixture.WaitForFoil(old, foil => foil is null);
        await fixture.WaitForFoil(renamed, foil => foil is { Consumption: 1, IsDeleted: false, Name.Value: "55", Category.Value: "Glanz" });
        await fixture.AssertSums();
        await fixture.WaitForFoil(renamed, foil => foil is { Consumption: 1, Name.Value: "55" });
        await fixture.Spools.RunReturn(renamed);
        await fixture.AssertConsumption(renamed, 0);
    }

    [Fact]
    public async Task RenameWithoutAnotherAmountRecordsNothing()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData old = await fixture.AddFoil("50", "Matt", 3);

        Assert.True(await fixture.Spools.UpdateSpool(old, "50", "Glanz", 3, 5));

        await fixture.AssertMovements(fixture.Get("50", "Glanz"), (InitialStock, 3, 3));
        await fixture.WaitForFoil(fixture.Get("50", "Glanz"), foil => foil is not null);
    }

    [Fact]
    public async Task NameOfADeletedFoilJoinsBothHistories()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData deleted = await fixture.AddFoil("50", "Matt", 8);
        await fixture.Spools.RunDecrement(deleted);
        await fixture.Spools.Delete(deleted.Id);
        SpoolData foil = await fixture.AddFoil("60", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.RunDecrement(foil);

        Assert.True(await fixture.Spools.UpdateSpool(foil with { Amount = 1 }, "50", "Matt", 1, 5));

        await fixture.AssertMovements(deleted, (InitialStock, 8, 8), (Withdrawal, -1, 7), (Deletion, -7, 0), (InitialStock, 3, 3), (Withdrawal, -1, 2), (Withdrawal, -1, 1));
        await fixture.WaitForFoil(deleted, state => state is { Consumption: 3, IsDeleted: false });
        await fixture.AssertSums();
        await fixture.WaitForFoil(deleted, state => state is { Consumption: 3, IsDeleted: false });
    }

    [Fact]
    public async Task HistoryContinuesWhenADeletedFoilIsCreatedAgain()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.Delete(foil.Id);

        await fixture.AddFoil("50", "Matt", 7);

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Withdrawal, -1, 2), (Deletion, -2, 0), (InitialStock, 7, 7));
        await fixture.WaitForFoil(foil, state => state is { Consumption: 1, IsDeleted: false });
    }

    [Fact]
    public async Task FoilsThatDifferOnlyByCaseOrCategoryHaveTheirOwnHistory()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData lower = await fixture.AddFoil("50a", "Matt", 1);
        SpoolData upper = await fixture.AddFoil("50A", "Matt", 2);
        SpoolData category = await fixture.AddFoil("50a", "Glanz", 3);

        await fixture.Spools.RunDecrement(upper);
        Assert.True(await fixture.Spools.UpdateSpool(category, "50b", "Glanz", 3, 5));

        await fixture.AssertMovements(lower, (InitialStock, 1, 1));
        await fixture.AssertMovements(upper, (InitialStock, 2, 2), (Withdrawal, -1, 1));
        await fixture.AssertMovements(fixture.Get("50b", "Glanz"), (InitialStock, 3, 3));
    }

    [Theory]
    [InlineData("BEFORE INSERT ON Spools")]
    [InlineData("BEFORE DELETE ON Spools")]
    [InlineData("BEFORE INSERT ON StockMovements")]
    public async Task FailedRenameKeepsTheHistoryAtTheOldName(string trigger)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Execute($"CREATE TRIGGER Fail {trigger} BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Spools.UpdateSpool(foil, "60", "Glanz", 4, 5));

        await fixture.AssertMovements(foil, (InitialStock, 3, 3));
        await fixture.Restart();
        Assert.Equal([foil], fixture.Stock);
        await fixture.WaitForFoil(foil, state => state is { Name.Value: "50", Category.Value: "Matt" });
    }
}
