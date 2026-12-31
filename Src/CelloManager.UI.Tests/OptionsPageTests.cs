// ReSharper disable All
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class OptionsPageTests : EditorTestContext
{
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Theory]
    [InlineData("options", "Allgemein")]
    [InlineData("options/general", "Allgemein")]
    [InlineData("options/cellomanager", "Cello Manager")]
    [InlineData("options/CelloManager", "Cello Manager")]
    [InlineData("options/unknown", "Allgemein")]
    public void AddressSelectsTheTab(string address, string expected)
    {
        IRenderedComponent<Router> app = OpenApp(address);

        Assert.Equal(expected, SelectedTab(app));
        Assert.EndsWith("/" + address, Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectingATabUpdatesTheAddress()
    {
        IRenderedComponent<Router> app = OpenApp("options");

        app.FindAll("[role=tab]").Single(tab => tab.TextContent.Trim() == "Cello Manager").Click();

        app.WaitForAssertion(() => Assert.Equal("Cello Manager", SelectedTab(app)));
        Assert.EndsWith("/options/cellomanager", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void NavigatingWhileThePageIsOpenSwitchesTheTab()
    {
        IRenderedComponent<Router> app = OpenApp("options/cellomanager");

        Navigation.NavigateTo("options");

        app.WaitForAssertion(() => Assert.Equal("Allgemein", SelectedTab(app)));
    }

    [Fact]
    public void OptionsIsTheLastNavigationLinkOutsideOfAnyGroup()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        IElement link = layout.FindAll("a[href]").Last();
        IElement grouped = layout.Find("a[href='Orders']");

        Assert.Equal("options", link.GetAttribute("href"));
        Assert.Equal("Optionen", link.TextContent.Trim());
        Assert.Same(layout.Find("a[href='']").ParentElement, link.ParentElement);
        Assert.NotSame(grouped.ParentElement, link.ParentElement);
    }

    private IRenderedComponent<Router> OpenApp(string address)
    {
        Navigation.NavigateTo(address);
        return Render<Router>(parameters => parameters
            .Add(router => router.AppAssembly, typeof(Options).Assembly)
            .Add(router => router.Found, routeData => builder =>
            {
                builder.OpenComponent<RouteView>(0);
                builder.AddAttribute(1, nameof(RouteView.RouteData), routeData);
                builder.CloseComponent();
            }));
    }

    private static string SelectedTab(IRenderedComponent<Router> app)
        => app.Find("[role=tab][aria-selected=true]").TextContent.Trim();
}
