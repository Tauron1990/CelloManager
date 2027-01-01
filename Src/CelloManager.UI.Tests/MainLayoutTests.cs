// ReSharper disable All
using System.Globalization;
using Bunit;
using CelloManager.UI.Layout;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Updates;
using Flare.Extensions;
using Flare.Theme.MaterialDesign3Expressive;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MainLayoutTests : BunitContext
{
    private const string TitleArea = ".flare-appbar__title";
    private const string TrailingArea = ".flare-appbar__trailing";
    private const string DrawerToggle = "header > button[aria-expanded]";

    private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;
    private readonly FakeSpoolPriceManager _prices = new();
    private readonly FakeSpoolManager _spools = new();
    private readonly FakeUpdateManager _updates = new();
    private readonly FakeFeedbackManager _feedback = new();
    private readonly FakeServerLogManager _serverLog = new();

    public MainLayoutTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddFlare(options => options.DefaultTheme = new MaterialDesign3ExpressiveTheme());
        Services.AddSingleton<ErrorDispatcher>();
        Services.AddSingleton<ISpoolManager>(_spools);
        Services.AddSingleton<ISpoolPriceManager>(_prices);
        Services.AddSingleton<IUpdateManager>(_updates);
        Services.AddSingleton<IFeedbackManager>(_feedback);
        Services.AddSingleton<IServerLogManager>(_serverLog);
        Services.AddSingleton<IHttpsManager>(new FakeHttpsManager());
        CelloManagerUI.Register(Services);
        Services.AddSingleton<IPageReloader>(new FakePageReloader());
        Services.GetRequiredService<LayoutData>().PageTitle = "Cello Folien";
    }

    [Fact]
    public void AuthorStandsAloneAtTheTrailingEdgeOfAFullWidthBar()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Assert.Equal("By Dr. Pixel", layout.Find(TrailingArea).TextContent.Trim());
        // The bar is a flex item of the layout's own bar and is only as wide as its content unless it grows.
        Assert.Contains("flex:1", CompactStyle(layout), StringComparison.Ordinal);
    }

    [Fact]
    public void FrameGrowsWithLongContentInsteadOfEndingAtTheWindowHeight()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        // FillHeight would fix the frame to the free height, so that long content runs past its end.
        AngleSharp.Dom.IElement paper = layout.Find("main .flare-paper");
        Assert.DoesNotContain("flare-fill", paper.ClassList);
        Assert.Contains("flex:10auto", (paper.GetAttribute("style") ?? "").Replace(" ", ""), StringComparison.Ordinal);
        Assert.DoesNotContain("flare-fill", paper.ParentElement!.ClassList);
    }

    [Fact]
    public void TitleAreaShowsApplicationPageAndTotalInThisOrder()
    {
        _prices.Total.OnNext(20);

        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        layout.WaitForAssertion(() => Assert.Matches(@"^\s*Cello Manager\s*Cello Folien\s*Gesamtwert: 20,00 €\s*$", TitleText(layout)));
    }

    [Theory]
    [InlineData(0, "Gesamtwert: 0,00 €")]
    [InlineData(1234.5, "Gesamtwert: 1.234,50 €")]
    [InlineData(99.999, "Gesamtwert: 100,00 €")]
    public void TotalIsFormattedAsEuro(double total, string expected)
    {
        _prices.Total.OnNext(SpoolPrice.From(total));

        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        layout.WaitForAssertion(() => Assert.EndsWith(expected, TitleText(layout).TrimEnd(), StringComparison.Ordinal));
    }

    [Fact]
    public void TotalIsHiddenUntilTheFirstValueArrivesAndFollowsChanges()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        Assert.Contains("Cello Folien", TitleText(layout), StringComparison.Ordinal);
        Assert.DoesNotContain("Gesamtwert", layout.Markup, StringComparison.Ordinal);

        _prices.Total.OnNext(20);
        layout.WaitForAssertion(() => Assert.Contains("Gesamtwert: 20,00 €", TitleText(layout), StringComparison.Ordinal));

        _prices.Total.OnNext(35.5);
        layout.WaitForAssertion(() => Assert.Contains("Gesamtwert: 35,50 €", TitleText(layout), StringComparison.Ordinal));
    }

    [Fact]
    public void PageTitleFollowsNavigation()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Services.GetRequiredService<LayoutData>().PageTitle = "Dashboard";

        layout.WaitForAssertion(() =>
                                {
                                    Assert.Contains("Dashboard", TitleText(layout), StringComparison.Ordinal);
                                    Assert.DoesNotContain("Cello Folien", TitleText(layout), StringComparison.Ordinal);
                                });
    }

    [Fact]
    public async Task DrawerToggleClosesAndReopensTheDrawer()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        AssertDrawerOpen(layout, true);

        await layout.Find(DrawerToggle).ClickAsync(new MouseEventArgs());
        AssertDrawerOpen(layout, false);

        // An unrelated render of the layout must not restore the initial state.
        layout.Render();
        AssertDrawerOpen(layout, false);

        await layout.Find(DrawerToggle).ClickAsync(new MouseEventArgs());
        AssertDrawerOpen(layout, true);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _spools.Dispose();
        _prices.Dispose();
        _updates.Dispose();
        _feedback.Dispose();
        _serverLog.Dispose();
        CultureInfo.CurrentCulture = _previousCulture;
    }

    private static void AssertDrawerOpen(IRenderedComponent<MainLayout> layout, bool expected)
    {
        Assert.Equal(expected ? "true" : "false", layout.Find(DrawerToggle).GetAttribute("aria-expanded"));
        Assert.Equal(expected, !layout.Find("nav[data-flare-top-layer]").HasAttribute("inert"));
    }

    private static string TitleText(IRenderedComponent<MainLayout> layout) => layout.Find(TitleArea).TextContent;

    private static string CompactStyle(IRenderedComponent<MainLayout> layout)
        => (layout.Find(".flare-appbar").GetAttribute("style") ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal);
}