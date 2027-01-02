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
using Xunit;
using OrdersPage = CelloManager.UI.Pages.Orders;

namespace CelloManager.UI.Tests;

/// <summary>When the buttons for PDFs are available, and saving a PDF as a file through their menus.</summary>
public sealed class PdfDownloadTests : PdfTestContext
{
    [Fact]
    public void DashboardShowsTheCardBesideTheFoils()
    {
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        IReadOnlyList<IElement> cards = page.FindAll(".flare-card");
        Assert.Equal(2, cards.Count);
        Assert.Contains("Anzahl Folien:", cards[0].TextContent, StringComparison.Ordinal);
        Assert.StartsWith("PDF", cards[1].TextContent.Trim(), StringComparison.Ordinal);
        Assert.DoesNotContain("PDF-Download", cards[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Offene Bestellungen: 0", cards[1].TextContent, StringComparison.Ordinal);
        Assert.Equal([StockList, CountList, OrderList], cards[1].QuerySelectorAll("button").Select(button => button.TextContent.Trim()).Where(text => text.Length > 0));
        Assert.Equal(6, cards[1].QuerySelectorAll("button").Length);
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

    [Fact]
    public void FoilViewOffersNoFileWithoutFoils()
        => Assert.DoesNotContain(Render<FoilsViewer>().FindAll("button"), button => HasText(button, FoilView));

    [Fact]
    public void AllOrdersAreOfferedOnlyWithAnOpenOrder()
    {
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        Assert.DoesNotContain(page.FindAll("button"), button => HasText(button, AllOrders));

        PendingOrder order = AddOrder(0);
        page.WaitForAssertion(() => AssertLocked(page, AllOrders, false));

        Orders.Pending.RemoveKey(order.Id);
        page.WaitForAssertion(() => Assert.DoesNotContain(page.FindAll("button"), button => HasText(button, AllOrders)));
    }

    [Theory]
    [InlineData(StockList, nameof(IDocumentManager.CreateStockList))]
    [InlineData(CountList, nameof(IDocumentManager.CreateCountList))]
    [InlineData(OrderList, nameof(IDocumentManager.CreateOrders))]
    public async Task DashboardMenuSavesItsFileWithoutAMessage(string button, string request)
    {
        AddData();
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        string silent = notifications.Markup;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));

        await Save(page, button);

        Assert.Equal([request], Documents.Requested);
        AssertSaved(1);
        Assert.Empty(Browser.Tabs);
        Assert.Equal(silent, notifications.Markup);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[role=menuitem]")));
    }

    [Fact]
    public async Task MenuOnTheCardSavesItsOrder()
    {
        AddOrder(0);
        PendingOrder older = AddOrder(-1);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        await Save(page, OneOrder, 1);

        Assert.Equal([$"{nameof(IDocumentManager.CreateOrder)} {older.Id}"], Documents.Requested);
        AssertSaved(1);
        Assert.Empty(Browser.Tabs);
    }

    [Fact]
    public async Task MenuAboveTheCardsSavesAllOrders()
    {
        AddOrder(0);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();
        page.WaitForAssertion(() => AssertLocked(page, AllOrders, false));

        await Save(page, AllOrders);

        Assert.Equal([nameof(IDocumentManager.CreateOrders)], Documents.Requested);
        AssertSaved(1);
        Assert.Empty(Browser.Tabs);
    }

    [Fact]
    public async Task FoilViewMenuSavesTheStockList()
    {
        Spools.Spools.AddOrUpdate(Matt50);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => AssertLocked(page, FoilView, false));

        await Save(page, FoilView);

        Assert.Equal([nameof(IDocumentManager.CreateStockList)], Documents.Requested);
        AssertSaved(1);
        Assert.Empty(Browser.Tabs);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AllButtonsAreLockedWhileAFileIsCreated(bool save, bool fails)
    {
        AddData();
        Documents.Gate = new TaskCompletionSource();
        Documents.RequestError = fails ? new HttpRequestException("Server nicht erreichbar") : null;
        IRenderedComponent<Dashboard> dashboard = Render<Dashboard>();
        dashboard.WaitForAssertion(() => AssertEnabled(dashboard, StockList, CountList, OrderList));
        IRenderedComponent<OrdersPage> orders = Render<OrdersPage>();
        orders.WaitForAssertion(() => AssertLocked(orders, OneOrder, false));
        await OpenMenu(orders, OneOrder);

        Task first = Use(dashboard, StockList, save);
        dashboard.WaitForAssertion(() => AssertEnabled(dashboard));

        // This menu was already open, the other page is opened while the file is still being created.
        orders.WaitForAssertion(() => Assert.True(orders.Find("[role=menuitem]").HasAttribute("disabled")));
        orders.WaitForAssertion(() => AssertLocked(orders, AllOrders, true));
        orders.WaitForAssertion(() => AssertLocked(orders, OneOrder, true));
        IRenderedComponent<FoilsViewer> foils = Render<FoilsViewer>();
        foils.WaitForAssertion(() => AssertLocked(foils, FoilView, true));
        Assert.False(Button(orders, "Abschließen").HasAttribute("disabled"));
        Assert.Empty(Browser.Tabs);

        Documents.Gate.SetResult();
        await first;

        dashboard.WaitForAssertion(() => AssertEnabled(dashboard, StockList, CountList, OrderList));
        orders.WaitForAssertion(() => AssertLocked(orders, AllOrders, false));
        orders.WaitForAssertion(() => AssertLocked(orders, OneOrder, false));
        foils.WaitForAssertion(() => AssertLocked(foils, FoilView, false));
        Assert.Equal([nameof(IDocumentManager.CreateStockList)], Documents.Requested);
        AssertSaved(save && !fails ? 1 : 0);
        Assert.Equal(save || fails ? 0 : 1, Browser.Tabs.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReasonForAMissingFileIsReported(bool save)
    {
        const string Reason = "Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.";
        AddData();
        Documents.Result = new ErrorMessage("PDF-Download", Reason);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        ErrorMessage error = await ReportedError(() => Use(page, OneOrder, save));

        Assert.Equal(Reason, error.Message);
        AssertSaved(0);
        Assert.Empty(Browser.Tabs);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailureIsReportedAndCanBeRepeated(bool whileSaving)
    {
        HttpRequestException failure = new("Server nicht erreichbar");
        AddData();
        Documents.RequestError = whileSaving ? null : failure;
        Download.Error = whileSaving ? failure : null;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));

        ErrorMessage error = await ReportedError(() => Save(page, OrderList));

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertSaved(0);

        Documents.RequestError = null;
        Download.Error = null;
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[role=menuitem]")));
        await Save(page, OrderList);
        AssertSaved(1);
    }
}
