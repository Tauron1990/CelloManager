// ReSharper disable All

using System.Collections.Concurrent;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Databases;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Databases;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.Databases;

/// <summary>Two disposable database files in WAL mode, as the server has them, and the manager that takes care of them.</summary>
internal sealed class DatabaseCareFixture : IDisposable
{
    public const int PageSize = 4096;

    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    private readonly string _directory = Directory.CreateTempSubdirectory("CelloManager.Tests-").FullName;
    private readonly List<DatabaseCareStatus> _received = [];
    private readonly IDisposable _subscription;

    /// <param name="access">Replaces the access to the first database.</param>
    public DatabaseCareFixture(Func<Func<Task>, Task>? access = null)
    {
        First = Path.Combine(_directory, "first.db");
        Second = Path.Combine(_directory, "second.db");
        Manager = new DatabaseCareManager(
            [new ServerDatabase(First, access ?? (action => action())), new ServerDatabase(Second, action => action())],
            Work,
            directory => Space(directory),
            Logger);
        _subscription = Manager.Status.Subscribe(status => { lock (_received) _received.Add(status); });
    }

    public string First { get; }

    public string Second { get; }

    public BackgroundWork Work { get; } = new();

    public RecordingLogger Logger { get; } = new();

    public DatabaseCareManager Manager { get; }

    public Func<string, FolderSpace> Space { get; set; } = _ => new FolderSpace("C", long.MaxValue);

    public DatabaseCareStatus Current
    {
        get
        {
            lock (_received) return _received.Count == 0 ? new DatabaseCareStatus() : _received[^1];
        }
    }

    public DatabaseCareStatus[] Received
    {
        get
        {
            lock (_received) return [.. _received];
        }
    }

    /// <summary>Creates a file with data on the given number of pages and a number of pages that deleted data has left behind.</summary>
    public static void Create(string path, int used, int deleted)
    {
        Execute(path, $"PRAGMA page_size = {PageSize}; PRAGMA journal_mode = WAL; CREATE TABLE Kept (Id INTEGER PRIMARY KEY, Data BLOB); CREATE INDEX IX_Kept ON Kept (Data); DROP INDEX IX_Kept;");
        Execute(path, $"INSERT INTO Kept (Data) VALUES (zeroblob({used * (PageSize - 4)}));");
        if(deleted == 0) return;

        Execute(path, $"CREATE TABLE Gone (Data BLOB); INSERT INTO Gone VALUES (zeroblob({deleted * (PageSize - 4)})); DROP TABLE Gone;");
    }

    /// <summary>Creates a file of which exactly a quarter is empty.</summary>
    public static void CreateWithEmptyQuarter(string path)
    {
        for (int deleted = 30; deleted < 50; deleted++)
        {
            for (int used = 90; used < 150; used++)
            {
                Create(path, used, deleted);
                DatabaseUsage usage = Measure(path);
                if(usage.Free * 4 == usage.Size) return;

                Delete(path);
            }
        }

        Assert.Fail("No file with an empty quarter was found");
    }

    public static DatabaseUsage Measure(string path)
        => new(Read(path, "PRAGMA page_count") * PageSize, Read(path, "PRAGMA freelist_count") * PageSize);

    public static long Read(string path, string sql)
    {
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    public static void Execute(string path, string sql)
    {
        using SqliteConnection connection = Open(path);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public static bool HasStatistics(string path) => Read(path, "SELECT COUNT(*) FROM sqlite_master WHERE name = 'sqlite_stat1'") == 1;

    public async Task<DatabaseCareStatus> WaitFor(Predicate<DatabaseCareStatus> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (true)
        {
            DatabaseCareStatus current = Current;
            if(condition(current)) return current;

            await Task.Delay(10, timeout.Token);
        }
    }

    public void Dispose()
    {
        _subscription.Dispose();
        SqliteConnection.ClearAllPools();
        Directory.Delete(_directory, true);
    }

    private static void Delete(string path)
    {
        foreach (string file in new[] { path, path + "-wal", path + "-shm" }) File.Delete(file);
    }

    // Without a pool, so that the last connection writes everything to the file.
    private static SqliteConnection Open(string path)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ConnectionString);
        connection.Open();
        return connection;
    }

    internal sealed class RecordingLogger : ILogger<DatabaseCareManager>
    {
        private readonly ConcurrentQueue<(LogLevel Level, string Text)> _entries = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => _entries.Enqueue((logLevel, formatter(state, exception)));

        public string[] Get(LogLevel level) => [.. _entries.Where(entry => entry.Level == level).Select(entry => entry.Text)];
    }
}
