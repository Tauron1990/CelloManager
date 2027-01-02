// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Jobs;
using Flare.Components;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The consumption in both lists of the jobs, as a table and as cards.</summary>
public sealed class JobConsumptionListTests : JobTestContext
{
    private const string OpenTab = "Offen";
    private const string CompletedTab = "Abgeschlossen";
    private const string Size = "2.500 · 70 × 100 cm";

    private static readonly DateTimeOffset Done = new(2027, 1, 7, 9, 0, 0, TimeSpan.Zero);

    public JobConsumptionListTests() => AddFoils(Foil("50", "Matt"));

    [Theory]
    [InlineData(OpenTab)]
    [InlineData(CompletedTab)]
    public void TableShowsTheConsumptionBelowTheSheets(string tab)
    {
        SendLengths(("Matt", 3000));
        PublishBoth(Part());

        IRenderedComponent<JobsPage> page = OpenPage();

        AssertTable(page, tab, Size, "2.500 m · ca. 0,9 Rollen");
        IElement[] cells = [.. Rows(Panel(page, tab))[0].QuerySelectorAll("td")];
        Assert.Contains(" m · ca.", Text(cells[^2]), StringComparison.Ordinal);
        Assert.Single(Rows(Panel(page, tab))[0].QuerySelectorAll("td"), cell => Text(cell).Contains("Rollen", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(OpenTab)]
    [InlineData(CompletedTab)]
    public void CardShowsTheConsumptionInALineOfItsOwn(string tab)
    {
        Width = Breakpoint.Md;
        SendLengths(("Matt", 3000));
        PublishBoth(Part());

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.Equal(["2.500 Bogen · 70 × 100 cm", "2.500 m · ca. 0,9 Rollen"], Lines(Assert.Single(Cards(Panel(page, tab)))).TakeLast(2)));
    }

    [Theory]
    [InlineData("100", 2500, 1, "5", "2.625 m · ca. 0,9 Rollen")]
    [InlineData("70", 5000, 2, "0", "7.000 m · ca. 2,4 Rollen")]
    [InlineData("100", 3000, 1, "0", "3.000 m · ca. 1,0 Rollen")]
    [InlineData("100", 8400, 1, "0", "8.400 m · ca. 2,8 Rollen")]
    [InlineData("100", 3000, 1, "0.1", "3.003 m · ca. 1,1 Rollen")]
    [InlineData("50.1", 100, 1, "0", "51 m · ca. 0,1 Rollen")]
    [InlineData("1", 1, 1, "0", "1 m · ca. 0,1 Rollen")]
    [InlineData("200", 1_000_000, 2, "100", "8.000.000 m · ca. 2.666,7 Rollen")]
    public void ConsumptionIsAlwaysRoundedUp(string length, int sheets, int sides, string waste, string expected)
    {
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(Number(waste)));
        SendLengths(("Matt", 3000));
        Jobs.Publish(Job("4711", Part() with { Length = Number(length), Sheets = sheets, Sides = sides }));

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.Equal(expected, Consumption(page, OpenTab)));
    }

    /// <summary>The 301 m shown would be 1.1 rolls, the exact 300.3 m are not even one.</summary>
    [Fact]
    public void RollsAreNotCalculatedFromTheRoundedMeters()
    {
        SendLengths(("Matt", 300.5m));
        Jobs.Publish(Job("4711", Part() with { Length = 100.1m, Sheets = 300 }));

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.Equal("301 m · ca. 1,0 Rollen", Consumption(page, OpenTab)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithoutALengthOnlyTheMetersAreShown(bool isLoaded)
    {
        if(isLoaded)
        {
            SendLengths(("Glanz", 3000));
        }

        PublishBoth(Part());

        IRenderedComponent<JobsPage> page = OpenPage();

        AssertTable(page, OpenTab, Size, "2.500 m");
        AssertTable(page, CompletedTab, Size, "2.500 m");
        SendLengths(("Matt", 3000));
        AssertTable(page, OpenTab, Size, "2.500 m · ca. 0,9 Rollen");
        AssertTable(page, CompletedTab, Size, "2.500 m · ca. 0,9 Rollen");
    }

    [Fact]
    public void MissingFoilStillHasAConsumption()
    {
        SendLengths(("Weg", 1000));
        Jobs.Publish(Job("4711", Part("10", "Weg")));

        IRenderedComponent<JobsPage> page = OpenPage();

        Assert.True(Contains(Row(page, OpenTab, "4711", "2.500 m · ca. 2,5 Rollen"), "gibt es nicht mehr"));
    }

    [Fact]
    public async Task ChangesFromOtherBrowsersAppearWithoutLoadingTheJobsAgain()
    {
        SendLengths(("Matt", 3000));
        Job open = Job("4711", Part(label: "Offenes"), Part(label: "Fertiges", completed: Done));
        Jobs.Publish(open, Job("4698", Part(completed: Done)));
        IRenderedComponent<JobsPage> page = OpenPage();
        AssertTable(page, CompletedTab, Size, "2.500 m · ca. 0,9 Rollen");
        int requests = Jobs.Requested.Count;

        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(50));
        page.WaitForAssertion(() => Assert.All(AllRows(page), row => Assert.True(Contains(row, "3.750 m · ca. 1,3 Rollen"), Text(row))));

        SendLengths(("Matt", 1000));
        page.WaitForAssertion(() => Assert.All(AllRows(page), row => Assert.True(Contains(row, "3.750 m · ca. 3,8 Rollen"), Text(row))));
        Assert.Equal(3, AllRows(page).Count);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(requests, Jobs.Requested.Count);

        Jobs.Publish(open with { Parts = open.Parts.ConvertAll(part => part with { Sheets = 1000 }) });
        page.WaitForAssertion(() => Assert.All(Rows(Open(page)), row => Assert.True(Contains(row, "1.500 m · ca. 1,5 Rollen"), Text(row))));
    }

    /// <summary>Jobs that are loaded later must use the same values as the ones before.</summary>
    [Fact]
    public async Task OlderJobsUseTheCurrentValues()
    {
        SendLengths(("Matt", 3000));
        Jobs.Publish(Enumerable.Range(1, 60).Select(number => Job($"Nr{number}", Part(completed: Done.AddMinutes(-number)))));
        IRenderedComponent<JobsPage> page = OpenPage();
        page.WaitForAssertion(() => Assert.Equal(50, Rows(Completed(page)).Count));
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(50));

        await Button(Completed(page), "Ältere anzeigen").ClickAsync();

        page.WaitForAssertion(() => Assert.Equal(60, Rows(Completed(page)).Count));
        Assert.All(Rows(Completed(page)), row => Assert.True(Contains(row, "3.750 m · ca. 1,3 Rollen"), Text(row)));
    }

    /// <summary>A value without the surcharge would be too low.</summary>
    [Fact]
    public void NothingIsShownBeforeTheSurchargeIsKnown()
    {
        Jobs.SendsConsumption = false;
        SendLengths(("Matt", 3000));
        PublishBoth(Part());

        IRenderedComponent<JobsPage> page = OpenPage();

        AssertTable(page, OpenTab, Size);
        AssertTable(page, CompletedTab, Size);
    }

    /// <summary>The page is opened again with the same view model.</summary>
    [Fact]
    public async Task ClosedPageFollowsNoChanges()
    {
        SendLengths(("Matt", 3000));
        PublishBoth(Part());
        AssertTable(OpenPage(), OpenTab, Size, "2.500 m · ca. 0,9 Rollen");

        await DisposeComponentsAsync();
        Assert.False(Jobs.CurrentConsumption.HasObservers);
        Assert.False(Prices.CurrentRollLengths.HasObservers);
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(50));
        IRenderedComponent<JobsPage> page = OpenPage();

        AssertTable(page, OpenTab, Size, "3.750 m · ca. 1,3 Rollen");
        AssertTable(page, CompletedTab, Size, "3.750 m · ca. 1,3 Rollen");
    }

    private void SendLengths(params (string Category, decimal Meters)[] entries)
        => Prices.CurrentRollLengths.OnNext(new RollLengthList([.. entries.Select(entry => new RollLength(SpoolCategory.From(entry.Category), entry.Meters))]));

    private void PublishBoth(JobPart part) => Jobs.Publish(Job("4711", part), Job("4698", part with { Completed = Done }));

    private static IReadOnlyList<IElement> AllRows(IRenderedComponent<JobsPage> page) => [.. Rows(Open(page)), .. Rows(Completed(page))];

    private static string Consumption(IRenderedComponent<JobsPage> page, string tab) => SheetLines(page, tab).Last();

    private static void AssertTable(IRenderedComponent<JobsPage> page, string tab, params string[] expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, SheetLines(page, tab)));

    /// <summary>The lines in the column "Bogen" of the only row.</summary>
    private static IEnumerable<string> SheetLines(IRenderedComponent<JobsPage> page, string tab)
        => Lines(Assert.Single(Rows(Panel(page, tab))).QuerySelectorAll("td")[^2]);

    /// <summary>The texts that stand below each other.</summary>
    private static IEnumerable<string> Lines(IElement element) => element.QuerySelectorAll(".job-text").Select(Text);

    private static decimal Number(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
