using System.Globalization;
using ColloManager.Services.Logic.Databases;
using Microsoft.Data.Sqlite;

namespace CelloManager.Core.Data;

/// <summary>A database file of the server and the care that it needs. Register every database here, so that it is included.</summary>
/// <param name="path">Path of the file.</param>
/// <param name="access">Runs an action when nothing else of the server uses the database.</param>
public sealed class ServerDatabase(string path, Func<Func<Task>, Task> access)
{
    // Long enough for EverTask, which writes to its database at any time.
    private const int CheckpointLimit = 10_000;

    public string Name { get; } = Path.GetFileName(path);

    public string Directory { get; } = Path.GetDirectoryName(Path.GetFullPath(path))!;

    public async Task<DatabaseUsage> Measure()
    {
        DatabaseUsage? usage = null;
        await Run(async connection => usage = await ReadUsage(connection).ConfigureAwait(false)).ConfigureAwait(false);
        return usage!;
    }

    /// <summary>Updates the statistics with which SQLite plans queries, for every table that needs it.</summary>
    public Task Optimize()
        // Without 0x10000 SQLite only checks tables that this connection has used, so it would do nothing.
        => Run(connection => Execute(connection, "PRAGMA optimize = 0x10002"));

    /// <summary>Writes the file again without empty space and returns by how many bytes it became smaller.</summary>
    public async Task<long> Compact()
    {
        long gain = 0;
        await Run(async connection =>
                  {
                      DatabaseUsage before = await ReadUsage(connection).ConfigureAwait(false);
                      await Execute(connection, "VACUUM").ConfigureAwait(false);
                      await ShrinkFile(connection).ConfigureAwait(false);
                      DatabaseUsage after = await ReadUsage(connection).ConfigureAwait(false);
                      gain = Math.Max(before.Size - after.Size, 0);
                  }).ConfigureAwait(false);
        return gain;
    }

    // VACUUM only writes to the write-ahead log; the file itself shrinks with a complete checkpoint.
    private static async Task ShrinkFile(SqliteConnection connection)
    {
        await Execute(connection, $"PRAGMA busy_timeout = {CheckpointLimit.ToString(CultureInfo.InvariantCulture)}").ConfigureAwait(false);
        if(await ReadNumber(connection, "PRAGMA wal_checkpoint(TRUNCATE)").ConfigureAwait(false) != 0)
        {
            throw new IOException("The database is compacted, but its file is in use and could not be shortened yet.");
        }
    }

    private static async Task<DatabaseUsage> ReadUsage(SqliteConnection connection)
    {
        long pageSize = await ReadNumber(connection, "PRAGMA page_size").ConfigureAwait(false);
        long pages = await ReadNumber(connection, "PRAGMA page_count").ConfigureAwait(false);
        long free = await ReadNumber(connection, "PRAGMA freelist_count").ConfigureAwait(false);
        return new DatabaseUsage(pages * pageSize, free * pageSize);
    }

    private static async Task Execute(SqliteConnection connection, string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        await using (command.ConfigureAwait(false))
        {
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }
    }

    private static async Task<long> ReadNumber(SqliteConnection connection, string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        await using (command.ConfigureAwait(false))
        {
            command.CommandText = sql;
            return Convert.ToInt64(await command.ExecuteScalarAsync().ConfigureAwait(false), CultureInfo.InvariantCulture);
        }
    }

    // A connection of its own, because VACUUM must not run in a transaction. ReadWrite never creates a missing file.
    private Task Run(Func<SqliteConnection, Task> action)
        => access(async () =>
                  {
                      SqliteConnection connection = new(
                          new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ConnectionString);
                      await using (connection.ConfigureAwait(false))
                      {
                          await connection.OpenAsync().ConfigureAwait(false);
                          await action(connection).ConfigureAwait(false);
                      }
                  });
}
