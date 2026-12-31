// ReSharper disable All

using System.Reactive.Subjects;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using OrdersPage = CelloManager.UI.Pages.Orders;

namespace CelloManager.UI.Tests;

/// <summary>The buttons for PDFs on the dashboard, in the foil view and on the orders page.</summary>
public sealed class PdfDownloadTests : OrderTestContext
{
    private const string StockList = "Bestandsliste";
    private const string CountList = "Inventurliste";
    private const string OrderList = "Bestellungen";
    private const string AllOrders = "Alle als PDF";
    private const string OneOrder = "PDF";
    private const string FoilView = "Bestand als PDF";

    private static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 2, 5);

    private readonly FakeDownload _download = new();

    public PdfDownloadTests() => Services.AddSingleton<IFlareDownload>(_download);

    [Fact]
    public void DashboardShowsTheCardBesideTheFoils()
    {
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        IReadOnlyList<IElement> cards = page.FindAll(".flare-card");
        Assert.Equal(2, cards.Count);
        Assert.Contains("Anzahl Folien:", cards[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("PDF-Download", cards[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Offene Bestellungen: 0", cards[1].TextContent, StringComparison.Ordinal);
        Assert.Equal([StockList, CountList, OrderList], cards[1].QuerySelectorAll("button").Select(button => button.TextContent.Trim()));
    }

    [Fact]
    public void NumberOfOpenOrdersFollowsOtherClients()
    {
        PendingOrder first = AddOrder(0);
        IRenderedComponent<Dashboard> page = Render<Dashboard>();
        page.WaitForAssertion(() => Assert.Contains("Offene Bestellungen: 1", page.Markup, StringComparison.Ordinal));

        PendingOrder second = AddOrder(1);
        page.WaitForAssertion(() => Assert.Contains("Offene Bestellungen: 2", page.Markup, StringComparison.Ordinal));

        Orders.Pending.RemoveKeys([first.Id, second.Id]);
        page.WaitForAssertion(() => Assert.Contains("Offene Bestellungen: 0", page.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public void ListsNeedAFoilAndOrdersAnOpenOrder()
    {
        IRenderedComponent<Dashboard> page = Render<Dashboard>();
        page.WaitForAssertion(() => AssertEnabled(page));

        Spools.Spools.AddOrUpdate(Matt50);
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList));

        PendingOrder order = AddOrder(0);
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));

        Spools.Spools.Clear();
        page.WaitForAssertion(() => AssertEnabled(page, OrderList));

        Orders.Pending.RemoveKey(order.Id);
        page.WaitForAssertion(() => AssertEnabled(page));
    }

    [Fact]
    public void ListsAreLockedUntilTheNumberOfFoilsIsKnown()
    {
        using ReplaySubject<SpoolAmount> count = new(1);
        Spools.CountOverride = count;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();
        page.WaitForAssertion(() => AssertEnabled(page));

        count.OnNext(SpoolAmount.NotSet);
        page.WaitForAssertion(() => AssertEnabled(page));

        count.OnNext(1);
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList));
    }

    [Theory]
    [InlineData(StockList, nameof(IDocumentManager.CreateStockList))]
    [InlineData(CountList, nameof(IDocumentManager.CreateCountList))]
    [InlineData(OrderList, nameof(IDocumentManager.CreateOrders))]
    public async Task DashboardButtonSavesItsFileWithoutAMessage(string button, string request)
    {
        AddData();
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        string silent = notifications.Markup;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        await Button(page, button).ClickAsync();

        Assert.Equal([request], Documents.Requested);
        AssertSaved(1);
        Assert.Equal(silent, notifications.Markup);
    }

    [Fact]
    public async Task ButtonOnTheCardSavesItsOrder()
    {
        AddOrder(0);
        PendingOrder older = AddOrder(-1);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        IElement[] buttons = [.. page.FindAll("button").Where(button => HasText(button, OneOrder))];
        Assert.Equal(2, buttons.Length);
        Assert.Equal(2, buttons.Select(button => button.GetAttribute("aria-label")).Distinct().Count());

        await buttons[1].ClickAsync();

        Assert.Equal([$"{nameof(IDocumentManager.CreateOrder)} {older.Id}"], Documents.Requested);
        AssertSaved(1);
    }

    [Fact]
    public async Task FoilViewSavesTheStockList()
    {
        Spools.Spools.AddOrUpdate(Matt50);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => Assert.False(Button(page, FoilView).HasAttribute("disabled")));

        await Button(page, FoilView).ClickAsync();

        Assert.Equal([nameof(IDocumentManager.CreateStockList)], Documents.Requested);
        AssertSaved(1);
    }

    [Fact]
    public void FoilViewOffersNoFileWithoutFoils()
        => Assert.DoesNotContain(Render<FoilsViewer>().FindAll("button"), button => HasText(button, FoilView));

    [Fact]
    public async Task AllOrdersAreOfferedOnlyWithAnOpenOrder()
    {
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        Assert.DoesNotContain(page.FindAll("button"), button => HasText(button, AllOrders));

        PendingOrder order = AddOrder(0);
        page.WaitForAssertion(() => Assert.False(Button(page, AllOrders).HasAttribute("disabled")));
        await Button(page, AllOrders).ClickAsync();

        Assert.Equal([nameof(IDocumentManager.CreateOrders)], Documents.Requested);
        AssertSaved(1);

        Orders.Pending.RemoveKey(order.Id);
        page.WaitForAssertion(() => Assert.DoesNotContain(page.FindAll("button"), button => HasText(button, AllOrders)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AllButtonsAreLockedWhileAFileIsCreated(bool fails)
    {
        AddData();
        Documents.Gate = new TaskCompletionSource();
        Documents.RequestError = fails ? new HttpRequestException("Server nicht erreichbar") : null;
        IRenderedComponent<Dashboard> dashboard = Render<Dashboard>();
        IElement clicked = Button(dashboard, StockList);

        Task first = clicked.ClickAsync();
        dashboard.WaitForAssertion(() => AssertEnabled(dashboard));

        // The other page is opened while the file is still being created.
        IRenderedComponent<OrdersPage> orders = Render<OrdersPage>();
        orders.WaitForAssertion(() =>
                                {
                                    Assert.True(Button(orders, AllOrders).HasAttribute("disabled"));
                                    Assert.True(Button(orders, OneOrder).HasAttribute("disabled"));
                                });
        IRenderedComponent<FoilsViewer> foils = Render<FoilsViewer>();
        foils.WaitForAssertion(() => Assert.True(Button(foils, FoilView).HasAttribute("disabled")));
        Assert.False(Button(orders, "Abschließen").HasAttribute("disabled"));

        Documents.Gate.SetResult();
        await first;

        dashboard.WaitForAssertion(() => AssertEnabled(dashboard, StockList, CountList, OrderList));
        orders.WaitForAssertion(() =>
                                {
                                    Assert.False(Button(orders, AllOrders).HasAttribute("disabled"));
                                    Assert.False(Button(orders, OneOrder).HasAttribute("disabled"));
                                });
        foils.WaitForAssertion(() => Assert.False(Button(foils, FoilView).HasAttribute("disabled")));
        Assert.Equal([nameof(IDocumentManager.CreateStockList)], Documents.Requested);
        AssertSaved(fails ? 0 : 1);
    }

    [Fact]
    public async Task ReasonForAMissingFileIsReported()
    {
        const string Reason = "Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.";
        AddData();
        Documents.Result = new ErrorMessage("PDF-Download", Reason);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        ErrorMessage error = await ReportedError(() => Button(page, OneOrder).ClickAsync());

        Assert.Equal(Reason, error.Message);
        AssertSaved(0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailureIsReportedAndCanBeRepeated(bool whileSaving)
    {
        HttpRequestException failure = new("Server nicht erreichbar");
        AddData();
        Documents.RequestError = whileSaving ? null : failure;
        _download.Error = whileSaving ? failure : null;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        ErrorMessage error = await ReportedError(() => Button(page, OrderList).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertSaved(0);

        Documents.RequestError = null;
        _download.Error = null;
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));
        await Button(page, OrderList).ClickAsync();
        AssertSaved(1);
    }

    private void AddData()
    {
        Spools.Spools.AddOrUpdate(Matt50);
        AddOrder(0);
    }

    private PendingOrder AddOrder(int day)
    {
        PendingOrder order = PendingOrder.New([Matt50], spool => spool.NeedAmount) with { Time = new DateTimeOffset(2026, 12, 29, 13, 30, 0, TimeSpan.Zero).AddDays(day) };
        Orders.Pending.AddOrUpdate(order);
        return order;
    }

    private void AssertSaved(int files)
    {
        Assert.Equal(files, _download.Files.Count);
        Assert.All(
            _download.Files,
            file =>
            {
                Assert.Equal(FakeDocumentManager.File.Name, file.Name);
                Assert.Equal(FakeDocumentManager.File.Content, file.Content);
                Assert.Equal("application/pdf", file.Type);
            });
    }

    private static void AssertEnabled(IRenderedComponent<Dashboard> page, params string[] enabled)
        => Assert.Equal(enabled, new[] { StockList, CountList, OrderList }.Where(text => !Button(page, text).HasAttribute("disabled")));

    private sealed class FakeDownload : IFlareDownload
    {
        public List<(string Name, byte[] Content, string? Type)> Files { get; } = [];

        /// <summary>Lets saving fail, for example because the connection to the browser was lost.</summary>
        public Exception? Error { get; set; }

        public ValueTask DownloadAsync(string filename, string content, string? mimeType = null, bool withBom = false) => throw new NotSupportedException();

        public ValueTask DownloadCsvAsync(string filename, string csv) => throw new NotSupportedException();

        public ValueTask DownloadBytesAsync(string filename, byte[] bytes, string? mimeType = null)
        {
            if(Error is not null)
            {
                return ValueTask.FromException(Error);
            }

            Files.Add((filename, bytes, mimeType));
            return ValueTask.CompletedTask;
        }
    }
}
