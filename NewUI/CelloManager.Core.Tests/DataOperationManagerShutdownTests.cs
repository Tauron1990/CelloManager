// ReSharper disable All
using CelloManager.Core.Data;
using CelloManager.Data;
using ColloManager.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

// ReSharper disable AccessToModifiedClosure

namespace CelloManager.Core.Tests;

public sealed class DataOperationManagerShutdownTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task WriteSubmittedAfterShutdownFailsWithoutRunning()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await database.Manager.Shutdown().WaitAsync(Timeout, TestContext.Current.CancellationToken);
        var executionCount = 0;

        Task<int> write = database.Manager.RunItem(new DatabaseWorkitem(
            _ =>
            {
                Interlocked.Increment(ref executionCount);
                return Task.CompletedTask;
            },
            _ => { }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => write.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.Equal(0, Volatile.Read(ref executionCount));
    }

    [Fact]
    public async Task QuerySubmittedAfterShutdownFailsPromptly()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await database.Manager.Shutdown().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Task<IEnumerable<string>> query = database.Manager.Query<OptionEntryDb, string>(
            db => db.Options,
            options => options.Select(option => option.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(() => query.WaitAsync(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task QueryReturnsResultsAfterQueuedWorkCompletes()
    {
        await using TestDatabase database = await TestDatabase.Create();

        IEnumerable<string> results = await database.Manager.Query<OptionEntryDb, string>(
            db => db.Options,
            options => options.Select(option => option.Id)).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.Empty(results);
    }

    [Fact]
    public async Task QueryPropagatesExecutionFailure()
    {
        await using TestDatabase database = await TestDatabase.Create();
        InvalidOperationException expected = new("Query conversion failed");

        InvalidOperationException actual = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                                                                                                   await database.Manager.Query<OptionEntryDb, string>(
                                                                                                       db => db.Options,
                                                                                                       _ => throw expected).WaitAsync(Timeout, TestContext.Current.CancellationToken));

        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task RejectedRepositoryWriteDoesNotChangeCache()
    {
        await using TestDatabase database = await TestDatabase.Create();
        ErrorDispatcher errorDispatcher = new(NullLoggerFactory.Instance);
        OptionsRepository repository = new(errorDispatcher, database.Manager);
        await repository.Init().WaitAsync(Timeout, TestContext.Current.CancellationToken);
        var changedItems = 0;
        using IDisposable subscription = repository.OptionChanges.Subscribe(changes =>
                                                                                Interlocked.Add(ref changedItems, changes.Count));
        await database.Manager.Shutdown().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
                                                                repository.AddOrUpdate("shutdown-test", "value", SerializerContext.Instance.String).WaitAsync(Timeout, TestContext.Current.CancellationToken));

        Assert.Equal(0, Volatile.Read(ref changedItems));
    }

    [Fact]
    public async Task ShutdownDrainsAcceptedWorkAndRacingSubmissionsEitherRunOrFail()
    {
        await using TestDatabase database = await TestDatabase.Create();
        TaskCompletionSource workerStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseWorker = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var executedItems = 0;
        Task<int> blockingWrite = database.Manager.RunItem(new DatabaseWorkitem(
            async _ =>
            {
                workerStarted.TrySetResult();
                await releaseWorker.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
                Interlocked.Increment(ref executedItems);
            },
            _ => { }));
        await workerStarted.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        TaskCompletionSource beginSubmissions = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool>[] racingWrites = Enumerable.Range(0, 32)
                                              .Select(_ => Task.Run(async () =>
                                                                    {
                                                                        await beginSubmissions.Task;
                                                                        try
                                                                        {
                                                                            // ReSharper disable once AccessToDisposedClosure
                                                                            await database.Manager.RunItem(new DatabaseWorkitem(
                                                                                _ =>
                                                                                {
                                                                                    Interlocked.Increment(ref executedItems);
                                                                                    return Task.CompletedTask;
                                                                                },
                                                                                _ => { })).WaitAsync(Timeout, TestContext.Current.CancellationToken);
                                                                            return true;
                                                                        }
                                                                        catch (InvalidOperationException)
                                                                        {
                                                                            return false;
                                                                        }
                                                                    }))
                                              .ToArray();
        Task shutdown = Task.Run(database.Manager.Shutdown, TestContext.Current.CancellationToken);
        beginSubmissions.TrySetResult();

        releaseWorker.TrySetResult();
        await Task.WhenAll(racingWrites).WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await Task.WhenAll(blockingWrite, shutdown).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        int acceptedRacingWrites = racingWrites.Count(write => write.Result);
        Assert.Equal(acceptedRacingWrites + 1, Volatile.Read(ref executedItems));
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _services;

        private TestDatabase(SqliteConnection connection, ServiceProvider services)
        {
            _connection = connection;
            _services = services;
            Manager = new DataOperationManager(
                NullLogger<DataOperationManager>.Instance,
                services.GetRequiredService<IServiceScopeFactory>());
        }

        public DataOperationManager Manager { get; }

        public async ValueTask DisposeAsync()
        {
            await Manager.Shutdown().WaitAsync(Timeout, TestContext.Current.CancellationToken);
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }

        public static async Task<TestDatabase> Create()
        {
            SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync();
            ServiceProvider services = new ServiceCollection()
                                      .AddLogging()
                                      .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                      .BuildServiceProvider();

            try
            {
                return new TestDatabase(connection, services);
            }
            catch
            {
                await services.DisposeAsync();
                await connection.DisposeAsync();
                throw;
            }
        }
    }
}