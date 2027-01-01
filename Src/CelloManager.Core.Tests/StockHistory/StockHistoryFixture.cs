// ReSharper disable All

using System.Collections.Concurrent;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.StockHistory;

/// <summary>The managers with an in-memory database that outlives a simulated restart, and a clock that only moves when told.</summary>
internal sealed class StockHistoryFixture : IAsyncDisposable
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly SqliteConnection _connection;
    private readonly ImportFileResolver _importFiles;
    private readonly ServiceProvider _services;
    private DataOperationManager _database = null!;
    private SpoolRepository _repository = null!;
    private OptionsRepository _options = null!;

    private StockHistoryFixture(SqliteConnection connection, string? importDirectory)
    {
        _connection = connection;
        _importFiles = importDirectory is null ? new ImportFileResolver() : new ImportFileResolver([importDirectory]);
        _services = new ServiceCollection().AddLogging().AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection)).BuildServiceProvider();
    }

    public TestClock Clock { get; } = new();

    public HistoryLogger Logger { get; } = new();

    public SpoolManager Spools { get; private set; } = null!;

    public OrderManager Orders { get; private set; } = null!;

    public StockHistoryManager History { get; private set; } = null!;

    public IEnumerable<SpoolData> Stock => _repository.SpoolItems;

    public static async Task<StockHistoryFixture> Create(string? importDirectory = null)
    {
        SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        StockHistoryFixture fixture = new(connection, importDirectory);
        await fixture.Open();
        return fixture;
    }

    public async Task Restart()
    {
        await Close();
        await Open();
    }

    public async Task<SpoolData> AddFoil(string name, string category, int amount = 3, int needAmount = 5)
    {
        Assert.True(await Spools.CreateSpool(name, category, amount, needAmount));
        return Get(name, category);
    }

    public SpoolData Get(string name, string category) => _repository.LookUp(name, category).Value;

    public int GetStock(SpoolData foil) => _repository.LookUp(foil.Id).Value.Amount.Value;

    public async Task<PendingOrder> PlaceOrder(params (string Name, string Category, int Amount)[] positions)
        => (await Orders.PlaceCustomOrder([.. positions.Select(position => new OrderPosition(position.Name, position.Category, position.Amount))]))!;

    /// <summary>Returns the newest movements first.</summary>
    public async Task<StockMovement[]> GetMovements(SpoolData? foil = null)
        => [.. (await History.GetMovements(new StockMovementQuery(foil?.Id, From: 0))).Movements];

    /// <summary>Compares all movements of the foil, the oldest first.</summary>
    public async Task AssertMovements(SpoolData foil, params (StockMovementKind Kind, int Amount, int Stock)[] expected)
        => Assert.Equal(expected, (await GetMovements(foil)).Reverse().Select(movement => (movement.Kind, movement.Amount, movement.Stock)));

    /// <summary>Waits for the published state of the foil; null means that the foil has no history.</summary>
    public async Task<StockHistoryFoil?> WaitForFoil(SpoolData foil, Predicate<StockHistoryFoil?> condition)
    {
        using IObservableCache<StockHistoryFoil, EntityId> foils = History.Foils.AsObservableCache();
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (true)
        {
            StockHistoryFoil? current = foils.Lookup(foil.Id) is { HasValue: true, Value: var found } ? found : null;
            if(condition(current))
            {
                return current;
            }

            await Task.Delay(10, timeout.Token);
        }
    }

    public Task AssertConsumption(SpoolData foil, int expected) => WaitForFoil(foil, state => state?.Consumption == expected);

    /// <summary>The sum of all movements must be the stock, also after reading everything from the database again.</summary>
    public async Task AssertSums()
    {
        await Restart();
        Dictionary<EntityId, int> sums = (await GetMovements()).GroupBy(movement => movement.SpoolId).ToDictionary(group => group.Key, group => group.Sum(movement => movement.Amount));
        Assert.All(_repository.SpoolItems, foil => Assert.Equal(foil.Amount.Value, sums[foil.Id]));
        Assert.All(sums.Where(sum => !_repository.LookUp(sum.Key).HasValue), sum => Assert.Equal(0, sum.Value));
    }

    public async Task Execute(string sql)
    {
        await using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    public async Task<long> Count(string sql)
    {
        await using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = sql;
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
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
        _repository = new SpoolRepository(errors, _database, NullLogger<SpoolRepository>.Instance, Clock);
        _options = new OptionsRepository(errors, _database);
        await _repository.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
        await _options.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
        History = new StockHistoryManager(_repository, _options, Logger);
        Spools = new SpoolManager(_repository, History, _importFiles, NullLogger<SpoolManager>.Instance);
        Orders = new OrderManager(_repository, new FixedOrderLevels(), NullLogger<OrderManager>.Instance);
    }

    private async Task Close()
    {
        await _database.Shutdown().WaitAsync(Limit, TestContext.Current.CancellationToken);
        _repository.Dispose();
    }

    internal sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    internal sealed class HistoryLogger : ILogger<StockHistoryManager>
    {
        public ConcurrentQueue<LogLevel> Levels { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Levels.Enqueue(logLevel);
    }
}
