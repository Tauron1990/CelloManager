// ReSharper disable All

using CelloManager.Data;
using ColloManager.Services.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>The update of a database that already contains data, as on the server of the user.</summary>
public sealed class JobMigrationTests
{
    private const string LastMigrationBefore = "20270101125132_AddFeedback";

    [Fact]
    public async Task ExistingDatabaseIsExtendedAndKeepsItsData()
    {
        SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using (SpoolDataBase context = CreateContext(connection))
        {
            await context.GetService<IMigrator>().MigrateAsync(LastMigrationBefore, TestContext.Current.CancellationToken);
        }

        string id = JobFixture.Matt50.Id.Value.ToString("D");
        await Read(
            connection,
            $"""
             INSERT INTO Spools (Id, Name, Category, Amount, NeedAmount) VALUES ('{id}', '50', 'Matt', 3, 5);
             INSERT INTO Options (Id, Value, VerifyData) VALUES ('11111111-1111-1111-1111-111111111111', 'x', 'y');
             INSERT INTO Prices (Id, Name, Lenght, Price) VALUES ('22222222-2222-2222-2222-222222222222', 'Matt', 1.5, 2.5);
             INSERT INTO Orders (Id, Spools, Time) VALUES ('33333333-3333-3333-3333-333333333333', '[]', '2026-12-01 10:00:00+00:00');
             INSERT INTO StockMovements (Time, SpoolId, Name, Category, Kind, Amount, Stock) VALUES ('2026-12-01 10:00:00+00:00', '{id}', '50', 'Matt', 9, 3, 3);
             INSERT INTO Feedback (Id, Kind, Text, Name, Time, Context, State) VALUES ('44444444-4444-4444-4444-444444444444', 0, 'Text', 'Petra', '2026-12-01 10:00:00+00:00', '', 0);
             SELECT '';
             """);
        string before = await ReadOldTables(connection);

        await using JobFixture fixture = await JobFixture.Create(connection);

        Assert.Empty(await fixture.GetOpen());
        Assert.Equal(before, await ReadOldTables(connection));
        await fixture.Add("Nach dem Update");
        await fixture.Restart();
        Assert.Equal(["Nach dem Update"], await fixture.GetOpenNames());
        Assert.Equal(before, await ReadOldTables(connection));
    }

    /// <summary>Without the foreign key, deleting jobs would leave their parts behind.</summary>
    [Fact]
    public async Task ModelMatchesTheMigrations()
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using SpoolDataBase context = CreateContext(connection);

        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Contains(context.Database.GetMigrations(), migration => migration.EndsWith("_AddJobs", StringComparison.Ordinal));
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Jobs JobId CASCADE", await Read(connection, """SELECT "table" || ' ' || "from" || ' ' || on_delete FROM pragma_foreign_key_list('JobParts')"""));
    }

    private static Task<string> ReadOldTables(SqliteConnection connection)
        => Read(
            connection,
            """
            SELECT (SELECT group_concat(Id || Name || Category || Amount || '/' || NeedAmount, ';') FROM Spools)
                || (SELECT group_concat(Id || Value || VerifyData, ';') FROM Options)
                || (SELECT group_concat(Id || Name || Lenght || Price, ';') FROM Prices)
                || (SELECT group_concat(Id || Spools || Time, ';') FROM Orders)
                || (SELECT group_concat(Number || Time || SpoolId || Name || Category || Kind || Amount || Stock, ';') FROM StockMovements)
                || (SELECT group_concat(Id || Kind || Text || Name || Time || Context || State, ';') FROM Feedback)
            """);

    private static async Task<string> Read(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return (await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!.ToString()!;
    }

    private static SpoolDataBase CreateContext(SqliteConnection connection) => new(new DbContextOptionsBuilder<SpoolDataBase>().UseSqlite(connection).Options);
}
