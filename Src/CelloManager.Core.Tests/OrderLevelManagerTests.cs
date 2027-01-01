// ReSharper disable All

using System.Collections.Concurrent;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests;

/// <summary>The stored order levels and their effect on the calculated order.</summary>
public sealed class OrderLevelManagerTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private static readonly OrderLevelSettings Default = Create((1, 1), (3, 2), (7, 3), (10, 5));
    private static readonly OrderLevelSettings Changed = Create((1, 2), (5, 4));
    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 9, 10);

    [Fact]
    public async Task EverySubscriberStartsWithTheCurrentLevelsOnly()
    {
        await using Fixture fixture = await Fixture.Create();
        await using Observer<OrderLevelSettings> first = new(fixture.Levels.Settings);
        await first.WaitFor(Default);

        Assert.Null(await fixture.Levels.SaveSettings(Changed));
        await first.WaitFor(Changed);
        await using Observer<OrderLevelSettings> second = new(fixture.Levels.Settings);
        await second.WaitFor(Changed);

        Assert.Equal([Default, Changed], first.Received);
        Assert.Equal([Changed], second.Received);
    }

    [Fact]
    public async Task LevelsAreStoredSortedAndSurviveARestart()
    {
        await using Fixture fixture = await Fixture.Create();
        Assert.Null(await fixture.Levels.SaveSettings(Create((10, 3), (1, 2), (5, 4))));

        await using Observer<OrderLevelSettings> current = new(fixture.Levels.Settings);
        await current.WaitFor(Create((1, 2), (5, 4), (10, 3)));
        await fixture.Restart();

        await using Observer<OrderLevelSettings> stored = new(fixture.Levels.Settings);
        await stored.WaitFor(Create((1, 2), (5, 4), (10, 3)));
        Assert.Single(stored.Received);
    }

    [Fact]
    public async Task ConcurrentFirstSavesAllSucceed()
    {
        await using Fixture fixture = await Fixture.Create();

        ErrorMessage?[] results = await Task.WhenAll(Enumerable.Range(1, 16).Select(number => Task.Run(() => fixture.Levels.SaveSettings(Create((1, number))))))
                                            .WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.All(results, Assert.Null);
        await using Observer<OrderLevelSettings> current = new(fixture.Levels.Settings);
        await fixture.Restart();
        await using Observer<OrderLevelSettings> stored = new(fixture.Levels.Settings);
        await stored.WaitUntil(settings => settings.Levels.Count == 1);
        await current.WaitFor(stored.Received.Single());
    }

    // On the first visit the user interface calls the manager without the endpoint and its checks.
    [Theory]
    [InlineData("null")]
    [InlineData("nullEntry")]
    [InlineData("empty")]
    [InlineData("withoutFirst")]
    [InlineData("duplicate")]
    [InlineData("zero")]
    [InlineData("tooHigh")]
    [InlineData("tooMany")]
    public async Task InvalidLevelsAreRejectedAndChangeNothing(string problem)
    {
        OrderLevelSettings invalid = problem switch
        {
            "null" => new OrderLevelSettings(null!),
            "nullEntry" => new OrderLevelSettings([new OrderLevel(1, 1), null!]),
            "empty" => Create(),
            "withoutFirst" => Create((2, 1)),
            "duplicate" => Create((1, 1), (3, 1), (3, 2)),
            "zero" => Create((1, 0)),
            "tooHigh" => Create((1, 1), (32767, 1)),
            _ => Create([.. Enumerable.Range(1, 21).Select(number => (number, 1))]),
        };
        await using Fixture fixture = await Fixture.Create();
        Assert.Null(await fixture.Levels.SaveSettings(Changed));

        ErrorMessage? error = await fixture.Levels.SaveSettings(invalid);

        Assert.False(string.IsNullOrWhiteSpace(error?.Message));
        await fixture.Restart();
        await using Observer<OrderLevelSettings> stored = new(fixture.Levels.Settings);
        await stored.WaitFor(Changed);
    }

    [Theory]
    [InlineData("{", null)]
    [InlineData("{}", null)]
    [InlineData("null", null)]
    [InlineData("""{"Levels":[null]}""", null)]
    [InlineData("""{"Levels":[]}""", null)]
    [InlineData("""{"Levels":[{"MinNeed":3,"Missing":1}]}""", null)]
    [InlineData("""{"Levels":[{"MinNeed":1,"Missing":0}]}""", null)]
    [InlineData(null, "Another.Type")]
    public async Task UnusableLevelsFallBackToTheDefaultWithAWarning(string? value, string? type)
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Levels.SaveSettings(Changed);
        await fixture.ChangeStoredEntry(entry => entry with { Value = value ?? entry.Value, VerifyData = type ?? entry.VerifyData });
        await fixture.Restart();
        await using Observer<OrderLevelSettings> observer = new(fixture.Levels.Settings);

        await observer.WaitFor(Default);
        Assert.Contains(LogLevel.Warning, fixture.Logger.Levels);

        Assert.Null(await fixture.Levels.SaveSettings(Changed));
        await observer.WaitFor(Changed);
    }

    [Fact]
    public async Task SavedLevelsDecideAboutTheNextOrderWithoutARestart()
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Spools.UpdateSpool(Matt50);
        await using Observer<bool> canOrder = new(fixture.Orders.CanOrder);
        await canOrder.WaitFor(false);
        Assert.Empty(await fixture.Orders.GetMissingPositions());
        Assert.IsNotType<PendingOrder>((await fixture.Orders.PlaceOrder()).Value);

        Assert.Null(await fixture.Levels.SaveSettings(Create((1, 1))));

        // Read at once, before the change has reached the stream.
        Assert.Equal([new OrderPosition("50", "Matt", 1)], await fixture.Orders.GetMissingPositions());
        await canOrder.WaitFor(true);
        Assert.Equal(0, await fixture.CountOrders());
        PendingOrder order = Assert.IsType<PendingOrder>((await fixture.Orders.PlaceOrder()).Value);
        Assert.Equal(1, order.Spools.Single().Spools.Single().Amount.Value);
        await canOrder.WaitFor(false);
    }

    [Fact]
    public async Task RaisedLevelsWithdrawTheNeedAndKeepOpenOrders()
    {
        await using Fixture fixture = await Fixture.Create();
        SpoolData matt70 = SpoolData.New("70", "Matt", 0, 4);
        await fixture.Spools.UpdateSpool(matt70);
        PendingOrder order = Assert.IsType<PendingOrder>((await fixture.Orders.PlaceOrder()).Value);
        await fixture.Spools.UpdateSpool(matt70 with { NeedAmount = 6 });
        await using Observer<bool> canOrder = new(fixture.Orders.CanOrder);
        await canOrder.WaitFor(true);

        Assert.Null(await fixture.Levels.SaveSettings(Create((1, 3))));

        await canOrder.WaitFor(false);
        Assert.Empty(await fixture.Orders.GetMissingPositions());
        Assert.IsNotType<PendingOrder>((await fixture.Orders.PlaceOrder()).Value);
        Assert.Equal(4, fixture.Spools.LookUpOrder(order.Id).Value.Spools.Single().Spools.Single().Amount.Value);
        Assert.Equal(1, await fixture.CountOrders());
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(1, 0, false)]
    [InlineData(0, 1, false)]
    public async Task LevelAboveTheNeedOrdersWhenNothingIsLeftOrOrdered(int stock, int ordered, bool expected)
    {
        await using Fixture fixture = await Fixture.Create();
        Assert.Null(await fixture.Levels.SaveSettings(Create((1, 10))));
        await fixture.Spools.UpdateSpool(SpoolData.New("50", "Matt", stock, 3));
        if(ordered > 0)
        {
            await fixture.Orders.PlaceCustomOrder([new("50", "Matt", ordered)]);
        }

        await using Observer<bool> canOrder = new(fixture.Orders.CanOrder);
        await canOrder.WaitFor(expected);
        PendingOrder? order = await fixture.Orders.PlaceOrder() is PendingOrder placed ? placed : null;
        Assert.Equal(expected ? 3 : null, order?.Spools.Single().Spools.Single().Amount.Value);
    }

    private static OrderLevelSettings Create(params (int MinNeed, int Missing)[] levels)
        => new([.. levels.Select(level => new OrderLevel(level.MinNeed, level.Missing))]);

    private sealed class Observer<TValue> : IAsyncDisposable
    {
        private readonly ConcurrentQueue<TValue> _received = new();
        private readonly IDisposable _subscription;
        private Exception? _error;

        public Observer(IObservable<TValue> source) => _subscription = source.Subscribe(_received.Enqueue, error => _error = error);

        public TValue[] Received => [.. _received];

        public Task WaitFor(TValue expected) => WaitUntil(value => EqualityComparer<TValue>.Default.Equals(value, expected));

        public async Task WaitUntil(Predicate<TValue> condition)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            timeout.CancelAfter(Limit);
            while (Received is not [.., { } last] || !condition(last))
            {
                Assert.Null(_error);
                await Task.Delay(10, timeout.Token);
            }
        }

        public ValueTask DisposeAsync()
        {
            _subscription.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class LevelLogger : ILogger<OrderLevelManager>
    {
        public ConcurrentQueue<LogLevel> Levels { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Levels.Enqueue(logLevel);
    }

    /// <summary>The managers with an in-memory database that outlives a simulated restart.</summary>
    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DataOperationManager _database;
        private readonly ServiceProvider _services;

        private Fixture(SqliteConnection connection)
        {
            _connection = connection;
            _services = new ServiceCollection().AddLogging().AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection)).BuildServiceProvider();
            _database = new DataOperationManager(NullLogger<DataOperationManager>.Instance, _services.GetRequiredService<IServiceScopeFactory>());
            Spools = new SpoolRepository(new ErrorDispatcher(NullLoggerFactory.Instance), _database, NullLogger<SpoolRepository>.Instance);
        }

        public SpoolRepository Spools { get; }

        public LevelLogger Logger { get; } = new();

        public OrderLevelManager Levels { get; private set; } = null!;

        public OrderManager Orders { get; private set; } = null!;

        public static async Task<Fixture> Create()
        {
            SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            Fixture fixture = new(connection);
            await fixture.Spools.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
            await fixture.Restart();
            return fixture;
        }

        public async Task Restart()
        {
            OptionsRepository options = new(new ErrorDispatcher(NullLoggerFactory.Instance), _database);
            await options.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
            Levels = new OrderLevelManager(options, Logger);
            Orders = new OrderManager(Spools, Levels, NullLogger<OrderManager>.Instance);
        }

        public async Task ChangeStoredEntry(Func<OptionEntryDb, OptionEntryDb> change)
        {
            await using SpoolDataBase context = CreateContext();
            OptionEntryDb entry = await context.Options.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
            context.Options.Update(change(entry));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        public async Task<int> CountOrders()
        {
            await using SpoolDataBase context = CreateContext();
            return await context.Orders.CountAsync(TestContext.Current.CancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            await _database.Shutdown().WaitAsync(Limit, TestContext.Current.CancellationToken);
            Spools.Dispose();
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }

        private SpoolDataBase CreateContext() => new(new DbContextOptionsBuilder<SpoolDataBase>().UseSqlite(_connection).Options);
    }
}
