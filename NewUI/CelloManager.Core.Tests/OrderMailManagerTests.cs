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

public sealed class OrderMailManagerTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private static readonly OrderMailSettings Changed = new("a@example.com", "Bestellung", "", "{{ gesamt }}", true);

    [Fact]
    public async Task EverySubscriberStartsWithTheCurrentSettingsOnly()
    {
        await using Fixture fixture = await Fixture.Create();
        await using Observer first = new(fixture.Manager);
        await first.WaitFor(OrderMailSettings.Default);

        Assert.Null(await fixture.Manager.SaveSettings(Changed));
        await first.WaitFor(Changed);
        await using Observer second = new(fixture.Manager);
        await second.WaitFor(Changed);

        Assert.Equal([OrderMailSettings.Default, Changed], first.Received);
        Assert.Equal([Changed], second.Received);
    }

    [Fact]
    public async Task SettingsSurviveARestart()
    {
        await using Fixture fixture = await Fixture.Create();
        Assert.Null(await fixture.Manager.SaveSettings(Changed));

        await using Observer observer = new(await fixture.Restart());

        await observer.WaitFor(Changed);
        Assert.Single(observer.Received);
    }

    [Fact]
    public async Task ConcurrentFirstSavesAllSucceed()
    {
        await using Fixture fixture = await Fixture.Create();

        ErrorMessage?[] results = await Task.WhenAll(
                                                 Enumerable.Range(0, 16).Select(number => Task.Run(() => fixture.Manager.SaveSettings(Changed with { Subject = $"S{number}" }))))
                                            .WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.All(results, Assert.Null);
        await using Observer current = new(fixture.Manager);
        await using Observer stored = new(await fixture.Restart());
        await stored.WaitUntil(settings => settings.Subject.StartsWith('S'));
        await current.WaitFor(stored.Received.Single());
    }

    [Theory]
    [InlineData("kein-empfaenger")]
    [InlineData("a@example.com,b@example.com")]
    [InlineData("Name <a@example.com>")]
    [InlineData(" ")]
    public Task InvalidRecipientIsRejected(string recipient) => AssertRejected(Changed with { Recipient = recipient });

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("eins\nzwei")]
    public Task InvalidSubjectIsRejected(string subject) => AssertRejected(Changed with { Subject = subject });

    [Fact]
    public async Task LengthsAreLimited()
    {
        await AssertRejected(Changed with { Subject = new string('x', 201) });
        await AssertRejected(Changed with { Salutation = new string('x', 201) });
        await AssertRejected(Changed with { Template = new string('x', 10_001) });

        await using Fixture fixture = await Fixture.Create();
        Assert.Null(await fixture.Manager.SaveSettings(new OrderMailSettings("", new string('x', 200), new string('x', 200), new string('x', 10_000), false)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n")]
    [InlineData("{{ for }}")]
    [InlineData("{{ unbekannt }}")]
    [InlineData("{{ for k in kategorien }}{{ for f in k.folien }}{{ f.anzahl }}{{ end }}{{ end }}")]
    public Task InvalidTemplateIsRejected(string template) => AssertRejected(Changed with { Template = template });

    [Fact]
    public async Task MailOfAnOpenOrderUsesTheStoredSettings()
    {
        await using Fixture fixture = await Fixture.Create();
        PendingOrder order = PendingOrder.New([SpoolData.New("50", "Matt", 0, 3)], spool => spool.NeedAmount);
        await fixture.Spools.AddOrder(order);
        await fixture.Manager.SaveSettings(Changed);

        OrderMail mail = Assert.IsType<OrderMail>((await fixture.Manager.CreateMail(order.Id)).Value);

        Assert.Equal("mailto:a@example.com?subject=Bestellung&body=3", mail.Link);
    }

    [Fact]
    public async Task CompletedOrderHasNoMail()
    {
        await using Fixture fixture = await Fixture.Create();

        ErrorMessage error = Assert.IsType<ErrorMessage>((await fixture.Manager.CreateMail(EntityId.CreateNew())).Value);

        Assert.Contains("nicht mehr offen", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{", null)]
    [InlineData("{}", null)]
    [InlineData(null, "Another.Type")]
    public async Task UnreadableSettingsFallBackToTheDefaultWithAWarning(string? value, string? type)
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Manager.SaveSettings(Changed);
        await fixture.ChangeStoredEntry(entry => entry with { Value = value ?? entry.Value, VerifyData = type ?? entry.VerifyData });
        await using Observer observer = new(await fixture.Restart());

        await observer.WaitFor(OrderMailSettings.Default);
        Assert.Contains(LogLevel.Warning, fixture.Logger.Levels);

        Assert.Null(await fixture.Manager.SaveSettings(Changed));
        await observer.WaitFor(Changed);
    }

    private static async Task AssertRejected(OrderMailSettings invalid)
    {
        await using Fixture fixture = await Fixture.Create();
        OrderMailSettings before = Changed with { Subject = "vorher" };
        Assert.Null(await fixture.Manager.SaveSettings(before));

        ErrorMessage? error = await fixture.Manager.SaveSettings(invalid);

        Assert.False(string.IsNullOrWhiteSpace(error?.Message));
        await using Observer stored = new(await fixture.Restart());
        await stored.WaitFor(before);
    }

    private sealed class Observer : IAsyncDisposable
    {
        private readonly ConcurrentQueue<OrderMailSettings> _received = new();
        private readonly IDisposable _subscription;
        private Exception? _error;

        public Observer(IOrderMailManager manager) => _subscription = manager.Settings.Subscribe(_received.Enqueue, error => _error = error);

        public OrderMailSettings[] Received => [.. _received];

        public Task WaitFor(OrderMailSettings expected) => WaitUntil(settings => settings == expected);

        public async Task WaitUntil(Predicate<OrderMailSettings> condition)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            timeout.CancelAfter(Limit);
            while (Received.LastOrDefault() is not { } last || !condition(last))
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

    private sealed class LevelLogger : ILogger<OrderMailManager>
    {
        public ConcurrentQueue<LogLevel> Levels { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Levels.Enqueue(logLevel);
    }

    /// <summary>The manager with an in-memory database that outlives a simulated restart.</summary>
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

        public OrderMailManager Manager { get; private set; } = null!;

        public static async Task<Fixture> Create()
        {
            SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            Fixture fixture = new(connection);
            await fixture.Spools.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
            await fixture.Restart();
            return fixture;
        }

        public async Task<OrderMailManager> Restart()
        {
            OptionsRepository options = new(new ErrorDispatcher(NullLoggerFactory.Instance), _database);
            await options.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
            return Manager = new OrderMailManager(options, Spools, Logger);
        }

        public async Task ChangeStoredEntry(Func<OptionEntryDb, OptionEntryDb> change)
        {
            await using SpoolDataBase context = new(new DbContextOptionsBuilder<SpoolDataBase>().UseSqlite(_connection).Options);
            OptionEntryDb entry = await context.Options.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
            context.Options.Update(change(entry));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            await _database.Shutdown().WaitAsync(Limit, TestContext.Current.CancellationToken);
            Spools.Dispose();
            await _services.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
