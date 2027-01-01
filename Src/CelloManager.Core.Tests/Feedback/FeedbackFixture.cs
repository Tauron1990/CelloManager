// ReSharper disable All

using System.Collections.Concurrent;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Feedback;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using DynamicData;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Feedback;

/// <summary>The feedback with an in-memory database that outlives a simulated restart, and a clock that only moves when told.</summary>
internal sealed class FeedbackFixture : IAsyncDisposable
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public static readonly FeedbackContext Context = new("3.2.0", "Bestellungen", "/Orders", "Edge 143 unter Windows", []);

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _services;
    private DataOperationManager _database = null!;

    private FeedbackFixture(SqliteConnection connection)
    {
        _connection = connection;
        _services = new ServiceCollection().AddLogging().AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection)).BuildServiceProvider();
    }

    public TestClock Clock { get; } = new();

    public FixedAccess Access { get; } = new();

    public RecordingLogger Logger { get; } = new();

    public FeedbackRepository Repository { get; private set; } = null!;

    public OptionsRepository Options { get; private set; } = null!;

    public FeedbackRetentionStore RetentionStore { get; private set; } = null!;

    public FeedbackManager Manager { get; private set; } = null!;

    public FeedbackCleanUp CleanUp { get; private set; } = null!;

    public static async Task<FeedbackFixture> Create(SqliteConnection? existing = null)
    {
        SqliteConnection connection = existing ?? new SqliteConnection("Data Source=:memory:");
        if(existing is null)
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
        }

        FeedbackFixture fixture = new(connection);
        try
        {
            await fixture.Open();
        }
        catch
        {
            // The worker of the database would otherwise stay behind and slow down other tests.
            await fixture.DisposeAsync();
            throw;
        }

        return fixture;
    }

    public static FeedbackSubmission NewSubmission(string text = "Text", string? name = null) => new(EntityId.CreateNew(), FeedbackKind.Problem, text, name, Context);

    public async Task<FeedbackEntry> Add(string text = "Text")
    {
        FeedbackSubmission submission = NewSubmission(text);
        Assert.Null(await Manager.Submit(submission));
        return Get(submission.Id)!;
    }

    public async Task<FeedbackEntry> AddClosed(string text, DateTimeOffset closed)
    {
        FeedbackEntry entry = await Add(text);
        DateTimeOffset now = Clock.Now;
        Clock.Now = closed;
        Assert.Equal(FeedbackResult.Done, await Manager.Update(entry.Id, FeedbackState.Done, null));
        Clock.Now = now;
        return Get(entry.Id)!;
    }

    public FeedbackEntry? Get(EntityId id) => Repository.GetAll().SingleOrDefault(entry => entry.Id == id);

    public string[] GetTexts() => [.. Repository.GetAll().Select(entry => entry.Text).Order(StringComparer.Ordinal)];

    public async Task Restart()
    {
        await Close();
        await Open();
    }

    public async Task Execute(string sql)
    {
        await using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await Close();
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task Open()
    {
        ErrorDispatcher errors = new(NullLoggerFactory.Instance);
        _database = new DataOperationManager(NullLogger<DataOperationManager>.Instance, _services.GetRequiredService<IServiceScopeFactory>());
        Repository = new FeedbackRepository(errors, _database, NullLogger<FeedbackRepository>.Instance);
        Options = new OptionsRepository(errors, _database);
        await Repository.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
        await Options.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
        RetentionStore = new FeedbackRetentionStore(Options, NullLogger<FeedbackRetentionStore>.Instance);
        Manager = new FeedbackManager(Repository, RetentionStore, Access, Clock, Logger);
        CleanUp = new FeedbackCleanUp(Repository, RetentionStore, Clock, NullLogger<FeedbackCleanUp>.Instance);
    }

    private async Task Close()
    {
        await _database.Shutdown().WaitAsync(Limit, TestContext.Current.CancellationToken);
        Repository.Dispose();
    }

    internal sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    internal sealed class FixedAccess : IFeedbackAccessSource
    {
        public FeedbackAccess Current { get; set; } = FeedbackAccess.ServerPc;

        public Task<FeedbackAccess> GetAccess() => Task.FromResult(Current);
    }

    internal sealed class RecordingLogger : ILogger<FeedbackManager>
    {
        public ConcurrentQueue<(LogLevel Level, string Text)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Enqueue((logLevel, formatter(state, exception)));
    }
}
