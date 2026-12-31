// ReSharper disable All
using System.Reactive.Subjects;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class DashboardTests : EditorTestContext
{
    [Fact]
    public void ValueShowsAPlaceholderUntilTheFirstTotalArrives()
    {
        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        Assert.Contains("Wert: –", CardText(page), StringComparison.Ordinal);
        Assert.DoesNotContain("-1", CardText(page), StringComparison.Ordinal);

        Prices.Total.OnNext(20);

        page.WaitForAssertion(() => Assert.Contains("Wert: 20,00 €", CardText(page), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, "Wert: 0,00 €")]
    [InlineData(1234.5, "Wert: 1.234,50 €")]
    public void ValueIsFormattedAsEuro(double total, string expected)
    {
        Prices.Total.OnNext(SpoolPrice.From(total));

        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        page.WaitForAssertion(() => Assert.Contains(expected, CardText(page), StringComparison.Ordinal));
    }

    [Fact]
    public void ValueShowsThePlaceholderForAnUnsetTotal()
    {
        Prices.Total.OnNext(SpoolPrice.NotSet);

        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        Assert.Contains("Wert: –", CardText(page), StringComparison.Ordinal);
    }

    [Fact]
    public void AmountShowsAPlaceholderUntilTheFirstCountArrives()
    {
        using ReplaySubject<SpoolAmount> count = new(1);
        Spools.CountOverride = count;

        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        Assert.Contains("Anzahl Folien: –", CardText(page), StringComparison.Ordinal);

        count.OnNext(0);
        page.WaitForAssertion(() => Assert.Contains("Anzahl Folien: 0", CardText(page), StringComparison.Ordinal));

        count.OnNext(12);
        page.WaitForAssertion(() => Assert.Contains("Anzahl Folien: 12", CardText(page), StringComparison.Ordinal));
    }

    [Fact]
    public void AmountShowsThePlaceholderForAnUnsetCount()
    {
        using ReplaySubject<SpoolAmount> count = new(1);
        count.OnNext(SpoolAmount.NotSet);
        Spools.CountOverride = count;

        IRenderedComponent<Dashboard> page = Render<Dashboard>();

        Assert.Contains("Anzahl Folien: –", CardText(page), StringComparison.Ordinal);
    }

    private static string CardText(IRenderedComponent<Dashboard> page) => page.Find(".flare-card").TextContent;
}
