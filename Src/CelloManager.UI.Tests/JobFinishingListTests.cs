// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Jobs;
using Flare.Components;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>The finishing in both lists of the jobs, as a table and as cards.</summary>
public sealed class JobFinishingListTests : JobTestContext
{
    private static readonly DateTimeOffset Done = new(2027, 1, 7, 9, 0, 0, TimeSpan.Zero);

    public JobFinishingListTests() => AddFoils(Foil("50", "Matt"));

    [Theory]
    [InlineData("Offen", "Dringlichkeit,Termin,Auftrag,Teil,Folie,Weiterverarbeitung,Bogen,")]
    [InlineData("Abgeschlossen", "Abgeschlossen,Auftrag,Teil,Folie,Weiterverarbeitung,Bogen,")]
    public void TableHasItsOwnColumnsForFinishingAndMenu(string tab, string headers)
    {
        PublishBoth(With("Arbeit A", "Arbeit B"), Part(label: "Ohne") with { Sides = 2 });

        IRenderedComponent<JobsPage> page = OpenPage();

        IElement row = Row(page, tab, "Arbeit A");
        string[] titles = headers.Split(',');
        Assert.Equal(titles, Panel(page, tab).QuerySelectorAll("thead th").Select(Text));
        int foil = Array.IndexOf(titles, "Folie");
        IElement[] cells = [.. row.QuerySelectorAll("td")];
        Assert.Equal(["50 Matt", "1 Seite"], Lines(cells[foil]));
        Assert.Equal("Arbeit A, Arbeit B", Text(cells[foil + 1]));
        IElement[] empty = [.. Row(page, tab, "Ohne").QuerySelectorAll("td")];
        Assert.Equal(["50 Matt", "2 Seiten"], Lines(empty[foil]));
        Assert.Equal(string.Empty, Text(empty[foil + 1]));
    }

    /// <summary>Beside the other buttons, the menu would slip into a second line in some widths.</summary>
    [Theory]
    [InlineData("Offen")]
    [InlineData("Abgeschlossen")]
    public void MenuIsAloneInTheLastCellOfEveryRow(string tab)
    {
        PublishBoth(Part(label: "Erstes"), Part(label: "Zweites"));

        IRenderedComponent<JobsPage> page = OpenPage();

        Row(page, tab, "Erstes");
        Assert.All(
            Rows(Panel(page, tab)),
            row =>
            {
                IElement[] cells = [.. row.QuerySelectorAll("td")];
                Assert.NotNull(Assert.Single(cells[^1].QuerySelectorAll("button")).GetAttribute("aria-haspopup"));
                Assert.Empty(cells[^2].QuerySelectorAll("button[aria-haspopup]"));
                Assert.NotEmpty(cells[^2].QuerySelectorAll("button"));
            });
    }

    [Theory]
    [InlineData("Offen")]
    [InlineData("Abgeschlossen")]
    public void CardNamesTheFinishingBelowTheFoil(string tab)
    {
        Width = Breakpoint.Md;
        PublishBoth(With("Arbeit A", "Arbeit B"), Part(label: "Ohne"));

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.Equal(2, Cards(Panel(page, tab)).Count));
        Assert.Equal(["50 Matt · 1 Seite", "Weiterverarbeitung: Arbeit A, Arbeit B", "2.500 Bogen · 70 × 100 cm", "2.500 m"], Lines(Cards(Panel(page, tab))[0]).TakeLast(4));
        Assert.DoesNotContain("Weiterverarbeitung", Text(Cards(Panel(page, tab))[1]), StringComparison.Ordinal);
        Assert.Single(Cards(Panel(page, tab))[0].QuerySelectorAll("button[aria-haspopup]"));
    }

    [Fact]
    public void RemovedEntryIsShownWithoutANote()
    {
        Jobs.CurrentFinishing.OnNext(new FinishingList(["Arbeit B"]));
        Jobs.Publish(Job("4711", With("Arbeit A")));

        IRenderedComponent<JobsPage> page = OpenPage();

        IElement row = Row(page, "Offen", "4711");
        Assert.Equal("Arbeit A", Text(row.QuerySelectorAll("td")[5]));
        Assert.DoesNotContain("nicht mehr", Text(row), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Breakpoint.Lg, "tbody tr td")]
    [InlineData(Breakpoint.Md, ".flare-card .job-text")]
    public void LongEntriesWrap(Breakpoint width, string selector)
    {
        string entry = new('x', 50);
        Width = width;
        Jobs.Publish(Job("4711", With(entry, "Arbeit B")));

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.NotEmpty(Open(page).QuerySelectorAll(selector)));
        IElement text = Open(page).QuerySelectorAll(".job-text").Single(element => element.TextContent.Contains(entry, StringComparison.Ordinal));
        Assert.Contains("overflow-wrap: anywhere", text.GetAttribute("style"), StringComparison.Ordinal);
    }

    /// <summary>The texts that stand below each other.</summary>
    private static IEnumerable<string> Lines(IElement element) => element.QuerySelectorAll(".job-text").Select(Text);

    private static JobPart With(params string[] entries) => Part(label: "Mit") with { Finishing = new FinishingList([.. entries]) };

    private void PublishBoth(params JobPart[] parts)
        => Jobs.Publish(
            Job("4711", [.. parts]),
            Job("4698", [.. parts.Select(part => part with { Completed = Done })]));
}
