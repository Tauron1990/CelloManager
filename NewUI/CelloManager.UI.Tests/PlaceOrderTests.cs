using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Components;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class PlaceOrderTests : OrderTestContext
{
    private const string Order = "Bestellen";

    public PlaceOrderTests() => Spools.Spools.AddOrUpdate(SpoolData.New("50", "Matt", 0, 5));

    [Fact]
    public void NavigationContainsTheOrdersPage()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Assert.Equal("Bestellungen", layout.Find("nav a[href='Orders']").TextContent.Trim());
    }

    [Fact]
    public void ButtonFollowsWhetherAnOrderIsPossible()
    {
        Orders.CanPlaceOrder.OnNext(false);
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => Assert.True(Button(page, Order).HasAttribute("disabled")));

        Orders.CanPlaceOrder.OnNext(true);
        page.WaitForAssertion(() => Assert.False(Button(page, Order).HasAttribute("disabled")));

        Orders.CanPlaceOrder.OnNext(false);
        page.WaitForAssertion(() => Assert.True(Button(page, Order).HasAttribute("disabled")));
    }

    [Theory]
    [InlineData(true, "Die Bestellung wurde angelegt.")]
    [InlineData(false, "Es gibt nichts zu bestellen.")]
    public async Task PlacingAnOrderReportsTheResult(bool placed, string expected)
    {
        Orders.CanPlaceOrder.OnNext(true);
        Orders.PlaceOrderResult = placed;
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => Assert.False(Button(page, Order).HasAttribute("disabled")));

        await Button(page, Order).ClickAsync();

        Assert.Equal(1, Orders.PlacedOrders);
        notifications.WaitForAssertion(() => Assert.Contains(expected, notifications.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FailedOrderIsReportedAndCanBeRepeated()
    {
        Orders.CanPlaceOrder.OnNext(true);
        Orders.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<FoilsViewer> page = Render<FoilsViewer>();
        page.WaitForAssertion(() => Assert.False(Button(page, Order).HasAttribute("disabled")));

        ErrorMessage error = await ReportedError(() => Button(page, Order).ClickAsync());
        Assert.Equal("Server nicht erreichbar", error.Message);

        Orders.RequestError = null;
        page.WaitForAssertion(() => Assert.False(Button(page, Order).HasAttribute("disabled")));
        await Button(page, Order).ClickAsync();
        Assert.Equal(1, Orders.PlacedOrders);
    }
}
