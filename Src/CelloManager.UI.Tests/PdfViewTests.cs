// ReSharper disable All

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

/// <summary>Showing a PDF in a new browser tab.</summary>
public sealed class PdfViewTests : PdfTestContext
{
    private const string BlockedMessage = "Der Browser hat den neuen Tab blockiert. Das PDF wurde stattdessen als Datei gespeichert.";

    [Theory]
    [InlineData(StockList, nameof(IDocumentManager.CreateStockList), "api/document-manager/view/stock-list")]
    [InlineData(CountList, nameof(IDocumentManager.CreateCountList), "api/document-manager/view/count-list")]
    [InlineData(OrderList, nameof(IDocumentManager.CreateOrders), "api/document-manager/view/orders")]
    public async Task DashboardButtonShowsItsPdfWithoutAMessage(string button, string request, string address)
    {
        AddData();
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        string silent = notifications.Markup;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        await Button(page, button).ClickAsync();

        Assert.Equal([request], Documents.Requested);
        Assert.Equal([address], Browser.Tabs);
        AssertSaved(0);
        Assert.Equal(silent, notifications.Markup);
    }

    [Fact]
    public async Task ButtonOnTheCardShowsItsOrder()
    {
        AddOrder(0);
        PendingOrder older = AddOrder(-1);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        await page.FindAll("button").Where(button => HasText(button, OneOrder)).ElementAt(1).ClickAsync();

        Assert.Equal([$"{nameof(IDocumentManager.CreateOrder)} {older.Id}"], Documents.Requested);
        Assert.Equal([$"api/document-manager/view/order/{older.Id}"], Browser.Tabs);
        AssertSaved(0);
    }

    [Fact]
    public async Task ButtonAboveTheCardsShowsAllOrders()
    {
        AddOrder(0);
        IRenderedComponent<OrdersPage> page = Render<OrdersPage>();

        await Button(page, AllOrders).ClickAsync();

        Assert.Equal([nameof(IDocumentManager.CreateOrders)], Documents.Requested);
        Assert.Equal(["api/document-manager/view/orders"], Browser.Tabs);
        AssertSaved(0);
    }

    [Fact]
    public async Task FoilViewShowsTheStockList()
    {
        Spools.Spools.AddOrUpdate(Matt50);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => Assert.False(Button(page, FoilView).HasAttribute("disabled")));

        await Button(page, FoilView).ClickAsync();

        Assert.Equal([nameof(IDocumentManager.CreateStockList)], Documents.Requested);
        Assert.Equal(["api/document-manager/view/stock-list"], Browser.Tabs);
        AssertSaved(0);
    }

    [Fact]
    public async Task FailureOpensNoTabAndCanBeRepeated()
    {
        AddData();
        Documents.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        ErrorMessage error = await ReportedError(() => Button(page, StockList).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Empty(Browser.Tabs);
        AssertSaved(0);

        Documents.RequestError = null;
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));
        await Button(page, StockList).ClickAsync();
        Assert.Single(Browser.Tabs);
    }

    [Fact]
    public async Task BlockedTabSavesTheFileAndSaysSo()
    {
        AddData();
        Browser.TabResult = TabResult.Blocked;
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        await Button(page, StockList).ClickAsync();

        AssertSaved(1);
        Assert.Equal([nameof(IDocumentManager.CreateStockList)], Documents.Requested);
        notifications.WaitForAssertion(() => Assert.Contains(BlockedMessage, notifications.Markup, StringComparison.Ordinal));
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));
    }

    [Fact]
    public async Task BlockedTabWithoutAFileReportsOnlyTheError()
    {
        AddData();
        Browser.TabResult = TabResult.Blocked;
        Download.Error = new InvalidOperationException("Speichern nicht möglich");
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        ErrorMessage error = await ReportedError(() => Button(page, StockList).ClickAsync());

        Assert.Equal("Speichern nicht möglich", error.Message);
        Assert.DoesNotContain(BlockedMessage, notifications.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnusableScriptIsReportedWithTheWayToSave()
    {
        AddData();
        Browser.TabResult = TabResult.Failed;
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        ErrorMessage error = await ReportedError(() => Button(page, StockList).ClickAsync());

        Assert.Equal("Das PDF ließ sich nicht in einem neuen Tab öffnen. Über den Pfeil neben dem Knopf lässt es sich als Datei speichern.", error.Message);
        AssertSaved(0);
        page.WaitForAssertion(() => AssertEnabled(page, StockList, CountList, OrderList));
    }

    [Fact]
    public void BothPartsOfEveryButtonHaveTheirOwnNames()
    {
        AddData();
        AddOrder(-1);
        IElement[] dashboard = Parts(Render<Dashboard>().FindAll("button"));
        IElement[] orders = Parts(Render<OrdersPage>().FindAll("button"));
        IElement[] foils = Parts(Render<FoilsViewer>().FindAll("button"));

        Assert.Equal((6, 6, 2), (dashboard.Length, orders.Length, foils.Length));
        foreach (IElement[] page in new[] { dashboard, orders, foils })
        {
            string[] names = [.. page.Select(Name)];
            Assert.DoesNotContain(names, string.IsNullOrWhiteSpace);
            Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
            Assert.DoesNotContain(names, name => name.Contains("More", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(names, name => name.Contains("herunterladen", StringComparison.Ordinal));
        }
    }

    /// <summary>Both parts of every button that has a menu.</summary>
    private static IElement[] Parts(IReadOnlyList<IElement> buttons)
        => [.. buttons.Where(button => button.ParentElement!.QuerySelector("[aria-haspopup=menu]") is not null && (button.TextContent.Contains("PDF", StringComparison.Ordinal) || HasText(button, StockList) || HasText(button, CountList) || HasText(button, OrderList)))
                      .SelectMany(button => new[] { button, Arrow(button) })];

    private static string Name(IElement button) => button.GetAttribute("aria-label") ?? button.TextContent.Trim();
}
