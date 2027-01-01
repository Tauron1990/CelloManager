// ReSharper disable All

using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using Microsoft.Data.Sqlite;
using Xunit;
using static ColloManager.Services.Logic.Foil.StockHistory.StockMovementKind;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>Every change of the stock is recorded together with the stock itself.</summary>
public sealed class StockRecordingTests
{
    private const string FailMovements = "CREATE TRIGGER Fail BEFORE INSERT ON StockMovements BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;";
    private const string FailSpools = "CREATE TRIGGER Fail BEFORE UPDATE ON Spools BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;";

    [Fact]
    public async Task ViewerBookingsAreWithdrawalsAndReceipts()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 1);

        await fixture.Spools.RunDecrement(foil);
        await fixture.Spools.RunDecrement(foil);
        fixture.Clock.Now += TimeSpan.FromHours(1);
        await fixture.Spools.RunIncrement(foil);

        await fixture.AssertMovements(foil, (InitialStock, 1, 1), (Withdrawal, -1, 0), (Receipt, 1, 1));
        StockMovement newest = (await fixture.GetMovements())[0];
        Assert.Equal(fixture.Clock.Now, newest.Time);
        Assert.Equal(("50", "Matt", foil.Id), (newest.Name.Value, newest.Category.Value, newest.SpoolId));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task EditorRecordsInitialStockCorrectionAndDeletion()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);

        Assert.True(await fixture.Spools.UpdateSpool(foil, "50", "Matt", 5, 5));
        // Only the needed amount changes, and then only the clicked difference counts.
        Assert.True(await fixture.Spools.UpdateSpool(fixture.Get("50", "Matt"), "50", "Matt", 5, 9));
        Assert.True(await fixture.Spools.UpdateSpool(foil with { Amount = 9 }, "50", "Matt", 0, 9));
        Assert.True(await fixture.Spools.UpdateSpool(fixture.Get("50", "Matt"), "50", "Matt", 2, 9));
        Assert.True(await fixture.Spools.Delete(foil.Id));
        Assert.False(await fixture.Spools.Delete(foil.Id));

        await fixture.AssertMovements(foil, (InitialStock, 3, 3), (Correction, 2, 5), (Correction, -5, 0), (Correction, 2, 2), (Deletion, -2, 0));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task BeginAndEndOfAFoilAreRecordedEvenWithoutStock()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 0);

        Assert.True(await fixture.Spools.Delete(foil.Id));
        Assert.Null(await fixture.Spools.ImportFromJson("""[{"Name":"50","Category":"Matt","Amount":0,"NeedAmount":5}]"""));
        // An editor that still shows the deleted foil creates it again.
        Assert.True(await fixture.Spools.Delete(foil.Id));
        Assert.True(await fixture.Spools.UpdateSpool(foil, "50", "Matt", 2, 5));

        await fixture.AssertMovements(foil, (InitialStock, 0, 0), (Deletion, 0, 0), (Import, 0, 0), (Deletion, 0, 0), (InitialStock, 2, 2));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task ImportRecordsNewAndChangedFoilsOnly()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData changed = await fixture.AddFoil("50", "Matt", 3);
        SpoolData same = await fixture.AddFoil("60", "Matt", 3);

        Assert.Null(await fixture.Spools.ImportFromJson(
                        """
                        [{"Name":"50","Category":"Matt","Amount":1,"NeedAmount":5},
                         {"Name":"60","Category":"Matt","Amount":3,"NeedAmount":8},
                         {"Name":"70","Category":"Matt","Amount":4,"NeedAmount":5}]
                        """));

        await fixture.AssertMovements(changed, (InitialStock, 3, 3), (Import, -2, 1));
        await fixture.AssertMovements(same, (InitialStock, 3, 3));
        await fixture.AssertMovements(fixture.Get("70", "Matt"), (Import, 4, 4));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task LegacyImportIsAnImport()
    {
        string directory = Directory.CreateTempSubdirectory("CelloManager.History-").FullName;
        try
        {
            string file = Path.Combine(directory, "App.db");
            await CreateLegacyDatabase(file);
            await using StockHistoryFixture fixture = await StockHistoryFixture.Create(directory);
            SpoolData existing = await fixture.AddFoil("50", "Matt", 3);

            Assert.Null(await fixture.Spools.ImportFromLegacy(file));

            await fixture.AssertMovements(existing, (InitialStock, 3, 3), (Import, 2, 5));
            await fixture.AssertMovements(fixture.Get("60", "Glanz"), (Import, 4, 4));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task InterruptedImportKeepsStockAndMovementOfTheImportedFoils()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        await fixture.Execute("CREATE TRIGGER Fail BEFORE INSERT ON StockMovements WHEN NEW.Name = '60' BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");

        Assert.NotNull(await fixture.Spools.ImportFromJson(
                           """[{"Name":"50","Category":"Matt","Amount":1,"NeedAmount":5},{"Name":"60","Category":"Matt","Amount":3,"NeedAmount":8}]"""));

        Assert.Equal("50", Assert.Single(fixture.Stock).Name.Value);
        await fixture.AssertMovements(fixture.Get("50", "Matt"), (Import, 1, 1));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task DeliveryRecordsTheDeliveredAmountAlsoForADeletedFoil()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData kept = await fixture.AddFoil("50", "Matt", 2);
        SpoolData deleted = await fixture.AddFoil("60", "Matt", 1);
        SpoolData missing = await fixture.AddFoil("70", "Matt", 1);
        PendingOrder order = await fixture.PlaceOrder(("50", "Matt", 4), ("60", "Matt", 3), ("70", "Matt", 2));
        PendingOrder discarded = await fixture.PlaceOrder(("50", "Matt", 9));
        Assert.True(await fixture.Spools.Delete(deleted.Id));

        Assert.True(await fixture.Orders.CompledOrder(order, false, [new(kept.Id, 1), new(deleted.Id, 3), new(missing.Id, 0)]));
        Assert.True(await fixture.Orders.CompledOrder(discarded, true));

        await fixture.AssertMovements(kept, (InitialStock, 2, 2), (Delivery, 1, 3));
        await fixture.AssertMovements(deleted, (InitialStock, 1, 1), (Deletion, -1, 0), (Delivery, 3, 3));
        await fixture.AssertMovements(missing, (InitialStock, 1, 1));
        await fixture.WaitForFoil(deleted, foil => foil is { IsDeleted: false });
        await fixture.AssertSums();
    }

    [Theory]
    [InlineData("withdraw")]
    [InlineData("receive")]
    [InlineData("return")]
    [InlineData("edit")]
    [InlineData("rename")]
    [InlineData("create")]
    [InlineData("delete")]
    [InlineData("deliver")]
    [InlineData("correct")]
    public async Task FailedMovementLeavesTheStockUnchanged(string booking)
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Spools.RunDecrement(foil);
        PendingOrder order = await fixture.PlaceOrder(("50", "Matt", 4));
        fixture.Clock.Now += TimeSpan.FromHours(1);
        StockMovement[] movements = await fixture.GetMovements();
        await fixture.Execute(FailMovements);

        await Assert.ThrowsAnyAsync<Exception>(() => booking switch
        {
            "withdraw" => fixture.Spools.RunDecrement(foil),
            "receive" => fixture.Spools.RunIncrement(foil),
            "return" => fixture.Spools.RunReturn(foil),
            "edit" => fixture.Spools.UpdateSpool(foil, "50", "Matt", 9, 5),
            "rename" => fixture.Spools.UpdateSpool(foil, "60", "Glanz", 9, 5),
            "create" => fixture.Spools.CreateSpool("60", "Matt", 1, 1),
            "delete" => fixture.Spools.Delete(foil.Id),
            "deliver" => fixture.Orders.CompledOrder(order, false),
            _ => fixture.Spools.CorrectStock([new StockCorrection(foil.Id, 9, 2)]),
        });

        await AssertUnchanged(fixture, foil, movements);
        await fixture.Restart();
        await AssertUnchanged(fixture, foil, movements);
        await fixture.Execute("DROP TRIGGER Fail;");
        await fixture.Spools.RunDecrement(foil);
        Assert.Equal(1, fixture.GetStock(foil));
        await fixture.AssertSums();
    }

    [Fact]
    public async Task FailedStockLeavesTheHistoryUnchanged()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 3);
        await fixture.Execute(FailSpools);

        await Assert.ThrowsAnyAsync<Exception>(() => fixture.Spools.RunDecrement(foil));

        await fixture.AssertMovements(foil, (InitialStock, 3, 3));
        await fixture.AssertConsumption(foil, 0);
        Assert.Equal(3, fixture.GetStock(foil));
    }

    [Fact]
    public async Task ParallelBookingsAreAllRecordedInOrder()
    {
        await using StockHistoryFixture fixture = await StockHistoryFixture.Create();
        SpoolData foil = await fixture.AddFoil("50", "Matt", 30);

        await Task.WhenAll(Enumerable.Range(0, 40).Select(number => Task.Run(() => number % 4 == 3 ? fixture.Spools.RunIncrement(foil) : fixture.Spools.RunDecrement(foil))))
                  .WaitAsync(StockHistoryFixture.Limit, TestContext.Current.CancellationToken);

        StockMovement[] movements = [.. (await fixture.GetMovements(foil)).Reverse()];
        Assert.Equal(10, fixture.GetStock(foil));
        Assert.Equal(41, movements.Length);
        Assert.Equal(movements.Skip(1).Select(movement => movement.Stock), movements.Zip(movements.Skip(1), (previous, next) => previous.Stock + next.Amount));
        await fixture.AssertSums();
    }

    private static async Task AssertUnchanged(StockHistoryFixture fixture, SpoolData foil, StockMovement[] movements)
    {
        Assert.Equal([foil with { Amount = 2 }], fixture.Stock);
        Assert.Equal(movements, await fixture.GetMovements());
        await fixture.AssertConsumption(foil, 1);
    }

    private static async Task CreateLegacyDatabase(string path)
    {
        await using SqliteConnection connection = new($"Data Source={path};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
                              CREATE TABLE CelloSpools (Id INTEGER PRIMARY KEY, Timestamp TEXT NOT NULL, Name TEXT NOT NULL, Type TEXT NOT NULL, Amount INTEGER NOT NULL, Neededamount INTEGER NOT NULL);
                              INSERT INTO CelloSpools VALUES (1, '2020-01-01 00:00:00', '60', 'Glanz', 4, 6), (2, '2020-01-01 00:00:00', '50', 'Matt', 5, 6);
                              """;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
