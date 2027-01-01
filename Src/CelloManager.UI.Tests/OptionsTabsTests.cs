// ReSharper disable All

using Bunit;
using CelloManager.UI.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class OptionsTabsTests : EditorTestContext
{
    [Fact]
    public void UpdateIsDirectlyBeforeTheMessages()
    {
        IRenderedComponent<Options> page = Render<Options>();

        Assert.Equal(["Allgemein", "Cello Manager", "Theme", "HTTPS", "Aktualisierung", "Meldungen"], page.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim()));
    }

    [Fact]
    public void GeneralNamesTheLicenseAndLinksToTheSourceCode()
    {
        IRenderedComponent<Options> page = Render<Options>();

        string text = page.Find("[role=tabpanel]").TextContent;
        Assert.Contains("Über CelloManager", text, StringComparison.Ordinal);
        Assert.Contains("GNU Affero General Public License, Version 3", text, StringComparison.Ordinal);
        Assert.Contains("ohne jede Gewährleistung", text, StringComparison.Ordinal);
        Assert.Equal("Quellcode", page.Find("a[href='https://github.com/Tauron1990/CelloManager']").TextContent.Trim());
    }

    [Theory]
    [InlineData("theme", "Theme")]
    [InlineData("https", "HTTPS")]
    [InlineData("update", "Aktualisierung")]
    [InlineData("messages", "Meldungen")]
    public void AddressAndTabBelongTogether(string address, string label)
    {
        IRenderedComponent<Options> page = Render<Options>(parameters => parameters.Add(options => options.Tab, address));
        Assert.Equal(label, page.Find("[role=tab][aria-selected=true]").TextContent.Trim());

        page.FindAll("[role=tab]").First().Click();
        page.FindAll("[role=tab]").Single(tab => tab.TextContent.Trim() == label).Click();

        Assert.EndsWith("/options/" + address, Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
    }
}
