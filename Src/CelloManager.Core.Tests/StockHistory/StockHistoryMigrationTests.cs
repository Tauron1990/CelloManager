// ReSharper disable All

using CelloManager.Core.Data;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>The update of a database that already contains data, as on the server of the user.</summary>
public sealed class StockHistoryMigrationTests : IAsyncLifetime
{
    private const string LastMigrationBefore = "20261210203554_AddOptions";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync(TestContext.Current.CancellationToken);
        await using SpoolDataBase context = CreateContext();
        await context.GetService<IMigrator>().MigrateAsync(LastMigrationBefore, TestContext.Current.CancellationToken);
        await Execute(
            $"""
             INSERT INTO Spools (Id, Name, Category, Amount, NeedAmount) VALUES
                 ('{Id("50a", "Matt")}', '50a', 'Matt', 3, 5),
                 ('{Id("50A", "Matt")}', '50A', 'Matt', 0, -1),
                 ('{Id("50a", "Glanz")}', '50a', 'Glanz', 32766, 5);
             INSERT INTO Options (Id, Value, VerifyData) VALUES ('11111111-1111-1111-1111-111111111111', 'x', 'y');
             INSERT INTO Prices (Id, Name, Lenght, Price) VALUES ('22222222-2222-2222-2222-222222222222', 'Matt', 1.5, 2.5);
             INSERT INTO Orders (Id, Spools, Time) VALUES ('33333333-3333-3333-3333-333333333333', '[]', '2026-12-01 10:00:00+00:00');
             """);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    [Fact]
    public async Task EveryFoilReceivesItsInitialStockExactlyOnce()
    {
        string before = await ReadOldTables();
        DateTimeOffset start = DateTimeOffset.UtcNow.AddSeconds(-1);

        StockMovement[] first = await Start();
        StockMovement[] second = await Start();

        Assert.Equal(
            new[] { ("50A", "Matt", 0), ("50a", "Glanz", 32766), ("50a", "Matt", 3) },
            first.Select(movement => (movement.Name.Value, movement.Category.Value, movement.Stock)).OrderBy(foil => foil.Item1, StringComparer.Ordinal).ThenBy(foil => foil.Item2, StringComparer.Ordinal));
        Assert.All(first, movement =>
                          {
                              Assert.Equal((StockMovementKind.InitialStock, movement.Stock), (movement.Kind, movement.Amount));
                              Assert.Equal(SpoolData.CreateId(movement.Name, movement.Category), movement.SpoolId);
                              Assert.InRange(movement.Time, start, DateTimeOffset.UtcNow.AddSeconds(1));
                          });
        Assert.Equal(first, second);
        Assert.Equal(before, await ReadOldTables());
    }

    [Fact]
    public async Task InterruptedUpdateIsRepeatedCompletely()
    {
        string before = await ReadOldTables();
        await Execute("CREATE TRIGGER Fail BEFORE INSERT ON __EFMigrationsHistory BEGIN SELECT RAISE(ABORT, 'Injected failure'); END;");
        await Assert.ThrowsAnyAsync<Exception>(Start);
        Assert.Equal("0", await Read("SELECT COUNT(*) FROM sqlite_master WHERE name = 'StockMovements'"));
        Assert.Equal(before, await ReadOldTables());

        await Execute("DROP TRIGGER Fail;");

        Assert.Equal(3, (await Start()).Length);
        Assert.Equal(3, (await Start()).Length);
    }

    [Fact]
    public async Task LockOfAKilledServerDoesNotBlockTheNextStart()
    {
        await Execute("INSERT INTO __EFMigrationsLock (Id, Timestamp) VALUES (1, '2027-01-01 00:00:00+00:00');");

        Assert.Equal(3, (await Start()).Length);
    }

    private static string Id(string name, string category) => SpoolData.CreateId(name, category).Value.ToString("D");

    private async Task<StockMovement[]> Start()
    {
        await using ServiceProvider services = new ServiceCollection().AddDbContext<SpoolDataBase>(options => options.UseSqlite(_connection)).BuildServiceProvider();
        DataOperationManager operations = new(NullLogger<DataOperationManager>.Instance, services.GetRequiredService<IServiceScopeFactory>());
        try
        {
            ErrorDispatcher errors = new(NullLoggerFactory.Instance);
            using SpoolRepository repository = new(errors, operations, NullLogger<SpoolRepository>.Instance);
            await repository.Init().WaitAsync(StockHistoryFixture.Limit, TestContext.Current.CancellationToken);
            Core.Logic.Foil.StockHistoryManager history = new(repository, new OptionsRepository(errors, operations), NullLogger<Core.Logic.Foil.StockHistoryManager>.Instance);
            return [.. (await history.GetMovements(new StockMovementQuery(From: 0))).Movements];
        }
        finally
        {
            await operations.Shutdown().WaitAsync(StockHistoryFixture.Limit, TestContext.Current.CancellationToken);
        }
    }

    private Task<string> ReadOldTables()
        => Read(
            """
            SELECT (SELECT group_concat(Id || Name || Category || Amount || '/' || NeedAmount, ';') FROM (SELECT * FROM Spools ORDER BY Id))
                || (SELECT group_concat(Id || Value || VerifyData, ';') FROM Options)
                || (SELECT group_concat(Id || Name || Lenght || Price, ';') FROM Prices)
                || (SELECT group_concat(Id || Spools || Time, ';') FROM Orders)
            """);

    private async Task<string> Read(string sql)
    {
        await using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = sql;
        return (await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!.ToString()!;
    }

    private async Task Execute(string sql)
    {
        await using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private SpoolDataBase CreateContext() => new(new DbContextOptionsBuilder<SpoolDataBase>().UseSqlite(_connection).Options);
}
