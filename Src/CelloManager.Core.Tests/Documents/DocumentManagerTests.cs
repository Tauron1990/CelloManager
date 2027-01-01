// ReSharper disable All

using System.Globalization;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil.Documents;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Documents;

public sealed class DocumentManagerTests
{
    private const string OrderClosed = "Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 2, 5);
    private static readonly SpoolData Gloss60 = SpoolData.New("60", "Glanz", 1, SpoolAmount.NotSet);

    [Theory]
    [InlineData("de-DE")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public async Task FilesAreNamedAfterTheLocalTimeOfTheServer(string caller)
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Spools.UpdateSpool(Matt50);
        PendingOrder order = await fixture.AddOrder(new DateTimeOffset(2026, 12, 29, 22, 59, 0, TimeSpan.Zero));
        CultureInfo culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(caller);

            Assert.Equal("Folienbestand-2027-01-01.pdf", File(await fixture.Manager.CreateStockList()).Name);
            Assert.Equal("Inventurliste-2027-01-01.pdf", File(await fixture.Manager.CreateCountList()).Name);
            Assert.Equal("Bestellungen-2027-01-01.pdf", File(await fixture.Manager.CreateOrders()).Name);
            Assert.Equal("Bestellung-2026-12-30-0059.pdf", File(await fixture.Manager.CreateOrder(order.Id)).Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public async Task FilesContainTheRequestedData()
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Spools.UpdateSpool(Matt50);
        PendingOrder first = await fixture.AddOrder(DateTimeOffset.UnixEpoch);
        await fixture.AddOrder(DateTimeOffset.UnixEpoch.AddDays(1));
        await fixture.AddOrder(DateTimeOffset.UnixEpoch.AddDays(2));

        Assert.Equal(1, PdfContent.CountPages(File(await fixture.Manager.CreateStockList()).Content));
        Assert.Equal(1, PdfContent.CountPages(File(await fixture.Manager.CreateCountList()).Content));
        Assert.Equal(1, PdfContent.CountPages(File(await fixture.Manager.CreateOrder(first.Id)).Content));
        Assert.Equal(3, PdfContent.CountPages(File(await fixture.Manager.CreateOrders()).Content));
    }

    [Fact]
    public async Task MissingDataIsReportedWithTheReason()
    {
        await using Fixture fixture = await Fixture.Create();

        Assert.Equal("Es gibt keine Folien.", Reason(await fixture.Manager.CreateStockList()));
        Assert.Equal("Es gibt keine Folien.", Reason(await fixture.Manager.CreateCountList()));
        Assert.Equal("Es gibt keine offenen Bestellungen.", Reason(await fixture.Manager.CreateOrders()));
        Assert.Equal(OrderClosed, Reason(await fixture.Manager.CreateOrder(EntityId.CreateNew())));
    }

    [Fact]
    public async Task FoilsAndOrdersAreIndependent()
    {
        await using Fixture fixture = await Fixture.Create();
        PendingOrder order = await fixture.AddOrder(DateTimeOffset.UnixEpoch);

        Assert.Equal("Es gibt keine Folien.", Reason(await fixture.Manager.CreateStockList()));
        File(await fixture.Manager.CreateOrders());

        Assert.True(await fixture.Spools.CompleteOrder(order, false));

        Assert.Equal(OrderClosed, Reason(await fixture.Manager.CreateOrder(order.Id)));
        Assert.Equal("Es gibt keine offenen Bestellungen.", Reason(await fixture.Manager.CreateOrders()));
        File(await fixture.Manager.CreateStockList());
    }

    [Fact]
    public async Task CreatingFilesChangesNothing()
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Spools.UpdateSpool(Matt50);
        await fixture.Spools.UpdateSpool(Gloss60);
        PendingOrder order = await fixture.AddOrder(DateTimeOffset.UnixEpoch);

        File(await fixture.Manager.CreateStockList());
        File(await fixture.Manager.CreateCountList());
        File(await fixture.Manager.CreateOrder(order.Id));
        File(await fixture.Manager.CreateOrders());

        Assert.Equal(new[] { Gloss60, Matt50 }.ToHashSet(), fixture.Spools.SpoolItems.ToHashSet());
        Assert.Same(order, fixture.Spools.LookUpOrder(order.Id).Value);
    }

    [Fact]
    public async Task SimultaneousRequestsAllGetACompleteFile()
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Spools.UpdateSpool(Matt50);
        PendingOrder order = await fixture.AddOrder(DateTimeOffset.UnixEpoch);
        await fixture.AddOrder(DateTimeOffset.UnixEpoch.AddDays(1));
        Func<Task<PdfFileResult>>[] requests =
        [
            fixture.Manager.CreateStockList, fixture.Manager.CreateCountList, fixture.Manager.CreateOrders, () => fixture.Manager.CreateOrder(order.Id),
        ];

        PdfFileResult[] results = await Task.WhenAll(Enumerable.Range(0, 40).Select(number => Task.Run(requests[number % 4])))
                                            .WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.All(results, (result, number) => Assert.Equal(number % 4 == 2 ? 2 : 1, PdfContent.CountPages(File(result).Content)));
    }

    [Fact]
    public async Task ListsWaitForAChangeThatIsBeingStored()
    {
        await using Fixture fixture = await Fixture.Create();
        await fixture.Spools.UpdateSpool(Matt50);
        await fixture.AddOrder(DateTimeOffset.UnixEpoch);
        using ManualResetEventSlim entered = new();
        using ManualResetEventSlim finish = new();
        Task change = Task.Run(() => fixture.Spools.ChangeSpool(
                                   Matt50.Id,
                                   StockMovementKind.Correction,
                                   _ =>
                                   {
                                       entered.Set();
                                       finish.Wait(Limit);
                                       return null;
                                   }));
        Assert.True(entered.Wait(Limit, TestContext.Current.CancellationToken));

        Task<PdfFileResult>[] requests = [];
        try
        {
            requests = [fixture.Manager.CreateStockList(), fixture.Manager.CreateCountList(), fixture.Manager.CreateOrders()];
            await Task.Delay(300, TestContext.Current.CancellationToken);
            Assert.All(requests, request => Assert.False(request.IsCompleted));
        }
        finally
        {
            finish.Set();
            await change;
        }

        Assert.All(await Task.WhenAll(requests).WaitAsync(Limit, TestContext.Current.CancellationToken), result => File(result));
    }

    private static PdfFile File(PdfFileResult result) => Assert.IsType<PdfFile>(result.Value);

    private static string Reason(PdfFileResult result) => Assert.IsType<ErrorMessage>(result.Value).Message;

    /// <summary>Half past ten in the evening in Greenwich, but already the next year at the server.</summary>
    private sealed class ServerTime : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Server", TimeSpan.FromHours(2), "Server", "Server");

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 31, 22, 30, 0, TimeSpan.Zero);
    }

    /// <summary>The manager with an in-memory database.</summary>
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
            Manager = new DocumentManager(Spools, new ServerTime(), NullLogger<DocumentManager>.Instance);
        }

        public SpoolRepository Spools { get; }

        public IDocumentManager Manager { get; }

        public static async Task<Fixture> Create()
        {
            SqliteConnection connection = new("Data Source=:memory:");
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            Fixture fixture = new(connection);
            await fixture.Spools.Init().WaitAsync(Limit, TestContext.Current.CancellationToken);
            return fixture;
        }

        public async Task<PendingOrder> AddOrder(DateTimeOffset time)
        {
            PendingOrder order = PendingOrder.New([Matt50], spool => spool.NeedAmount) with { Time = time };
            await Spools.AddOrder(order);
            return order;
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
