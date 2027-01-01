// ReSharper disable All

using System.Collections.Concurrent;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using CelloManager.Core;
using EverTask.Logger;
using ColloManager.Services.Logic.Databases;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The back end with the real scheduler and disposable databases that outlive a restart. Collects warnings and errors.</summary>
internal sealed class DatabaseCareServer : IAsyncDisposable
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private readonly ConcurrentQueue<(string Category, string Text)> _problems = new();

    public string DatabaseDirectory { get; } = Directory.CreateTempSubdirectory("CelloManager.Tests-").FullName;

    public string Spools => Path.Combine(DatabaseDirectory, "spools.db");

    public string Tasks => Path.Combine(DatabaseDirectory, "tasks.db");

    /// <summary>All warnings and errors.</summary>
    public IEnumerable<string> Problems => _problems.Select(problem => problem.Text);

    /// <summary>Without those of EverTask, which plans a missed run twice at the start and reports that it has ignored the second one.</summary>
    public IEnumerable<string> OwnProblems => _problems.Where(problem => problem.Category.StartsWith("CelloManager.", StringComparison.Ordinal)).Select(problem => problem.Text);

    public async Task Run(Func<IServiceProvider, Task> action)
    {
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Logging.AddProvider(new ProblemCollector(_problems));
        builder.Services.AddBackEndServices(DatabaseDirectory);

        // EverTask otherwise writes directly to the console.
        builder.Services.RemoveAll(typeof(IEverTaskLogger<>));
        builder.Services.AddSingleton(typeof(IEverTaskLogger<>), typeof(ForwardingLogger<>));
        using IHost host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
        try
        {
            await action(host.Services);
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
        }
    }

    public static async Task WaitFor(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (!condition())
        {
            await Task.Delay(50, timeout.Token);
        }
    }

    /// <summary>Waits for the end of the nightly run, which then publishes the first values.</summary>
    public static async Task WaitForNightlyRun(IServiceProvider services)
        => await services.GetRequiredService<IDatabaseCareManager>().Status.FirstAsync(status => status.Usage is not null).ToTask(TestContext.Current.CancellationToken).WaitAsync(Limit);

    public static long Read(string database, string sql)
    {
        using SqliteConnection connection = Open(database);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    public static int Execute(string database, string sql)
    {
        using SqliteConnection connection = Open(database);
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteNonQuery();
    }

    /// <summary>Leaves the given number of empty bytes in the database.</summary>
    public static void AddEmptySpace(string database, int bytes)
        => Execute(database, $"CREATE TABLE Gone (Data BLOB); INSERT INTO Gone VALUES (zeroblob({bytes})); DROP TABLE Gone;");

    public static long ReadEmptyPages(string database) => Read(database, "PRAGMA freelist_count");

    public static bool HasStatistics(string database) => Read(database, "SELECT COUNT(*) FROM sqlite_master WHERE name = 'sqlite_stat1'") == 1;

    // EverTask still writes the end of a task after the host has stopped.
    public async ValueTask DisposeAsync()
    {
        for (int attempt = 1; ; attempt++)
        {
            // Pooled connections keep the database files locked on Windows.
            SqliteConnection.ClearAllPools();
            try
            {
                Directory.Delete(DatabaseDirectory, true);
                return;
            }
            catch (IOException) when (attempt < 100)
            {
                await Task.Delay(50);
            }
        }
    }

    private static SqliteConnection Open(string database)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder { DataSource = database, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ConnectionString);
        connection.Open();
        return connection;
    }

    private sealed class ForwardingLogger<T>(ILogger<T> inner) : IEverTaskLogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => inner.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => inner.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => inner.Log(logLevel, eventId, state, exception, formatter);
    }

    private sealed class ProblemCollector(ConcurrentQueue<(string, string)> problems) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CategoryLogger(categoryName, problems);

        public void Dispose()
        {
        }
    }

    private sealed class CategoryLogger(string category, ConcurrentQueue<(string, string)> problems) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            // EF Core reports this for the migrations of EverTask whenever it creates their database.
            if(IsEnabled(logLevel) && eventId.Id != 20410) problems.Enqueue((category, $"{formatter(state, exception)} {exception}"));
        }
    }
}
