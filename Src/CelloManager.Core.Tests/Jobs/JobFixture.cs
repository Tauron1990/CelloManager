// ReSharper disable All

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Core.Logic.Jobs;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Core.Tests.Jobs;

/// <summary>The jobs with an in-memory database that outlives a simulated restart, a clock that only moves when told, and everything that is logged or reported.</summary>
internal sealed class JobFixture : IAsyncDisposable
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 3, 5);
    public static readonly SpoolData Glanz30 = SpoolData.New("30", "Glanz", 2, 5);

    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _services;
    private readonly RecordingLoggerFactory _loggers = new();
    private DataOperationManager _database = null!;
    private ErrorDispatcher _errors = null!;
    private IDisposable _errorSubscription = null!;

    private JobFixture(SqliteConnection connection)
    {
        _connection = connection;
        _services = new ServiceCollection().AddLogging(builder => builder.AddProvider(_loggers).SetMinimumLevel(LogLevel.Trace))
                                           .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                           .BuildServiceProvider();
    }

    public TestClock Clock { get; } = new();

    /// <summary>Everything that was logged, by the application and by Entity Framework.</summary>
    public IReadOnlyCollection<string> Log => _loggers.Entries;

    /// <summary>Everything that was sent to the messages of the user interface.</summary>
    public ConcurrentQueue<string> Reported { get; } = new();

    public SpoolRepository Repository { get; private set; } = null!;

    public OptionsRepository Options { get; private set; } = null!;

    public SpoolManager Spools { get; private set; } = null!;

    public JobManager Manager { get; private set; } = null!;

    public JobCleanUp CleanUp { get; private set; } = null!;

    public static async Task<JobFixture> Create(SqliteConnection? existing = null)
    {
        SqliteConnection connection = existing ?? new SqliteConnection("Data Source=:memory:");
        if(existing is null)
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
        }

        JobFixture fixture = new(connection);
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

    public static JobPart NewPart(string? label = null, SpoolData? foil = null)
        => new(EntityId.CreateNew(), label, (foil ?? Matt50).Name, (foil ?? Matt50).Category, 1, 48.7m, 33m, 2500);

    public static Job NewJob(string name = "4711", params JobPart[] parts)
        => new(EntityId.CreateNew(), EntityId.CreateNew(), name, "Müller", new DateOnly(2027, 1, 8), JobUrgency.Rush, parts.Length == 0 ? [NewPart()] : [.. parts]);

    /// <summary>What a form sends that was opened with the given state.</summary>
    public static SaveJobRequest Edit(Job opened, Func<Job, Job>? change = null)
        => new((change?.Invoke(opened) ?? opened) with { Version = EntityId.CreateNew() }, [opened.Version]);

    public async Task<Job> Add(string name = "4711", params JobPart[] parts)
    {
        Job job = NewJob(name, parts);
        Assert.Equal(JobResult.Done(false), await Manager.Create(new SaveJobRequest(job, [])));
        return await GetOpen(job.Id);
    }

    public async Task<Job> AddCompleted(string name, DateTimeOffset completed, params JobPart[] parts)
    {
        Job job = await Add(name, parts);
        DateTimeOffset now = Clock.Now;
        Clock.Now = completed;
        foreach (JobPart part in job.Parts)
        {
            Assert.Equal(JobOutcome.Done, (await Manager.CompletePart(job.Id, part.Id)).Outcome);
        }

        Clock.Now = now;
        return Assert.Single((await Manager.GetCompleted(int.MaxValue)).Jobs, candidate => candidate.Id == job.Id);
    }

    public async Task<ImmutableList<Job>> GetOpen() => (await Manager.Jobs.FirstAsync().Timeout(Limit)).Open;

    public async Task<Job> GetOpen(EntityId id) => Assert.Single(await GetOpen(), job => job.Id == id);

    public async Task<string[]> GetOpenNames() => [.. (await GetOpen()).Select(job => job.Name).Order(StringComparer.Ordinal)];

    public async Task<string[]> GetCompletedNames(int count = 50) => [.. (await Manager.GetCompleted(count)).Jobs.Select(job => job.Name)];

    public async Task Restart()
    {
        await Close();
        await Open();
    }

    public async Task<object?> Execute(string sql)
    {
        await using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await Close();
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task Open()
    {
        _errors = new ErrorDispatcher(_loggers);
        _errorSubscription = _errors.Errors.Subscribe(error => Reported.Enqueue(error.ToString()));
        _database = new DataOperationManager(_loggers.CreateLogger<DataOperationManager>(), _services.GetRequiredService<IServiceScopeFactory>());
        Repository = new SpoolRepository(_errors, _database, _loggers.CreateLogger<SpoolRepository>(), Clock);
        Options = new OptionsRepository(_errors, _database);
        await Repository.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
        await Options.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
        Spools = new SpoolManager(Repository, new FixedStockHistory(), new ImportFileResolver(), _loggers.CreateLogger<SpoolManager>());
        JobRetentionStore retention = new(Options, _loggers.CreateLogger<JobRetentionStore>());
        JobFinishingStore finishing = new(Options, _loggers.CreateLogger<JobFinishingStore>());
        JobConsumptionStore consumption = new(Options, _loggers.CreateLogger<JobConsumptionStore>());
        Manager = new JobManager(Repository, retention, finishing, consumption, Clock, _loggers.CreateLogger<JobManager>());
        CleanUp = new JobCleanUp(Repository, retention, Clock, _loggers.CreateLogger<JobCleanUp>());
    }

    private async Task Close()
    {
        await _database.Shutdown().WaitAsync(Limit, TestContext.Current.CancellationToken);
        Repository.Dispose();
        _errorSubscription.Dispose();
        _errors.Dispose();
    }

    internal sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class RecordingLoggerFactory : ILoggerFactory, ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _entries = new();

        public IReadOnlyCollection<string> Entries => _entries;

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(_entries);

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger(ConcurrentQueue<string> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => entries.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");
    }
}
