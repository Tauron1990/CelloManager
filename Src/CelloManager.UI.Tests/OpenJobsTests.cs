// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Flare.Components;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The list of the open jobs with its actions.</summary>
public sealed class OpenJobsTests : JobTestContext
{
    private const string Secret = "Geheim";
    private static readonly DateTimeOffset Done = new(2027, 1, 7, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MenuShowsTheJobsDirectlyBelowTheDashboard()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        List<IElement> links = [.. layout.FindAll("nav a")];

        Assert.Equal("Dashboard", links[0].TextContent.Trim());
        Assert.Equal("Aufträge", links[1].TextContent.Trim());
        Assert.Equal("jobs", links[1].GetAttribute("href"));
    }

    [Fact]
    public void LoadingIndicatorStaysUntilTheJobsArrive()
    {
        IRenderedComponent<JobsPage> page = OpenPage();
        Assert.NotNull(Open(page).QuerySelector("[role=progressbar]"));
        Assert.DoesNotContain("Keine offenen Aufträge", Text(Open(page)), StringComparison.Ordinal);
        Assert.NotNull(Completed(page).QuerySelector("[role=progressbar]"));

        Jobs.Publish();

        page.WaitForAssertion(() => Assert.Contains("Keine offenen Aufträge", Text(Open(page)), StringComparison.Ordinal));
        page.WaitForAssertion(() => Assert.Contains("Keine abgeschlossenen Aufträge", Text(Completed(page)), StringComparison.Ordinal));
        Assert.Null(page.Find("[role=tabpanel]").QuerySelector("[role=progressbar]"));
        Assert.Single(page.FindAll("button"), button => button.TextContent.Trim() == NewTitle);
    }

    [Fact]
    public void RowShowsEverythingAboutThePart()
    {
        AddFoils(Foil("50", "Matt"));
        JobPart first = Part(label: "Umschlag");
        JobPart second = Part() with { Sides = 2, Width = 48.7m, Length = 33, Sheets = 800 };
        Jobs.Publish(Job("4711", first, second) with { Customer = "Müller", Urgency = JobUrgency.Urgent });

        IRenderedComponent<JobsPage> page = OpenPage();

        IElement row = Row(page, "Offen", "Umschlag");
        Assert.True(Contains(row, "Dringend", "15.01.2027", "4711", "Müller", "50 Matt", "2.500 · 70 × 100 cm"), Text(row));
        Assert.NotNull(row.QuerySelector(".job-urgency--urgent"));
        Assert.True(Contains(Row(page, "Offen", "Teil 2"), "800 · 48,7 × 33 cm"));
        Assert.Equal("2 Seiten", Text(Rows(Open(page))[1].QuerySelectorAll("td")[4].QuerySelectorAll(".job-text")[^1]));
        Assert.DoesNotContain("überfällig", Text(Open(page)), StringComparison.Ordinal);
        Assert.DoesNotContain("gibt es nicht mehr", Text(Open(page)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(JobUrgency.Normal, "Normal", ".job-urgency")]
    [InlineData(JobUrgency.Rush, "Eilig", ".job-urgency--rush")]
    [InlineData(JobUrgency.Urgent, "Dringend", ".job-urgency--urgent")]
    public void UrgencyIsAWordBesideTheColor(JobUrgency urgency, string word, string color)
    {
        Jobs.Publish(Job("4711") with { Urgency = urgency });

        IRenderedComponent<JobsPage> page = OpenPage();

        Assert.NotNull(Row(page, "Offen", "4711", word).QuerySelector(color));
    }

    [Fact]
    public void RowsAreSortedByUrgencyDateAndName()
    {
        DateOnly early = new(2027, 1, 10);
        DateOnly late = new(2027, 1, 20);
        Jobs.Publish(
            Job("F", Part(label: "F1"), Part(label: "F2")) with { DueDate = late },
            Job("b") with { DueDate = early },
            Job("Ä") with { DueDate = early },
            Job("D") with { DueDate = late, Urgency = JobUrgency.Urgent },
            Job("E") with { DueDate = early, Urgency = JobUrgency.Rush },
            Job("Z") with { DueDate = early, Urgency = JobUrgency.Urgent });

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.Equal(7, Rows(Open(page)).Count));
        Assert.Equal(["Z", "D", "E", "Ä", "b", "F", "F"], Rows(Open(page)).Select(row => row.QuerySelectorAll("td")[2].TextContent.Trim()));
        Assert.Equal(["F1", "F2"], Rows(Open(page)).Skip(5).Select(row => row.QuerySelectorAll("td")[3].TextContent.Trim()));
    }

    [Fact]
    public void OnlyOpenPartsOfLateJobsAreOverdueInTheTimeZoneOfTheBrowser()
    {
        Jobs.Publish(
            Job("Alt", Part(label: "Offenes"), Part(label: "Fertiges", completed: Done)) with { DueDate = new DateOnly(2027, 1, 8) },
            Job("Heute") with { DueDate = new DateOnly(2027, 1, 9) });

        IRenderedComponent<JobsPage> page = OpenPage();

        Assert.True(Contains(Row(page, "Offen", "Offenes"), "überfällig"));
        Assert.False(Contains(Row(page, "Offen", "Fertiges"), "überfällig"));
        Assert.False(Contains(Row(page, "Offen", "Heute"), "überfällig"));
    }

    [Fact]
    public void OnlyOpenPartsNameAMissingFoil()
    {
        AddFoils(Foil("30", "Glanz"));
        Jobs.Publish(Job("4711", Part(label: "Offenes"), Part(label: "Fertiges", completed: Done), Part("30", "Glanz", "Anderes")));
        IRenderedComponent<JobsPage> page = OpenPage();

        Assert.True(Contains(Row(page, "Offen", "Offenes"), "50 Matt", "gibt es nicht mehr"));
        Assert.False(Contains(Row(page, "Offen", "Fertiges"), "gibt es nicht mehr"));
        Assert.False(Contains(Row(page, "Offen", "Anderes"), "gibt es nicht mehr"));
        Assert.False(Button(Row(page, "Offen", "Offenes"), "Erledigt").HasAttribute("disabled"));

        AddFoils(Foil("50", "Matt"));
        page.WaitForAssertion(() => Assert.False(Contains(Row(page, "Offen", "Offenes"), "gibt es nicht mehr")));
    }

    [Fact]
    public void FoilsAreNotMissingWhileTheyAreStillLoading()
    {
        Spools.CountOverride = System.Reactive.Linq.Observable.Return(SpoolAmount.From(3));
        Jobs.Publish(Job("4711"));

        IRenderedComponent<JobsPage> page = OpenPage();

        Assert.False(Contains(Row(page, "Offen", "4711"), "gibt es nicht mehr"));
    }

    [Fact]
    public void ChangesFromOtherBrowsersAppear()
    {
        IRenderedComponent<JobsPage> page = OpenPage();
        Job job = Job("4711");
        Jobs.Publish(job);
        Row(page, "Offen", "4711");

        Jobs.Publish(job with { Name = "4712" });
        Row(page, "Offen", "4712");

        Jobs.Publish();
        page.WaitForAssertion(() => Assert.Empty(Rows(Open(page))));
    }

    [Fact]
    public async Task PartIsCompletedAtOnceAndStaysUntilTheJobIsFinished()
    {
        Jobs.Publish(Job("4711", Part(label: "Umschlag"), Part(label: "Beileger")));
        IRenderedComponent<JobsPage> page = OpenPage();

        await Button(Row(page, "Offen", "Umschlag"), "Erledigt").ClickAsync();

        page.WaitForAssertion(() => Assert.True(Contains(Row(page, "Offen", "Umschlag"), "✓ Erledigt", "Rückgängig")));
        Assert.Contains("job-completed", Row(page, "Offen", "Umschlag").ClassList);
        Assert.DoesNotContain("job-completed", Row(page, "Offen", "Beileger").ClassList);
        Assert.Equal("Umschlag", Rows(Open(page))[0].QuerySelectorAll("td")[3].TextContent.Trim());
        Assert.Empty(Snackbars);

        await Button(Row(page, "Offen", "Umschlag"), "Rückgängig").ClickAsync();
        page.WaitForAssertion(() => Assert.False(Contains(Row(page, "Offen", "Umschlag"), "Rückgängig")));
    }

    [Fact]
    public async Task LastPartMovesTheJobAndASnackbarSaysSo()
    {
        Jobs.Publish(Job(Secret, Part(label: "Umschlag"), Part(label: "Beileger", completed: Done)));
        IRenderedComponent<JobsPage> page = OpenPage();

        await Button(Row(page, "Offen", "Umschlag"), "Erledigt").ClickAsync();

        page.WaitForAssertion(() => Assert.Empty(Rows(Open(page))));
        page.WaitForAssertion(() => Assert.Equal(2, Rows(Completed(page)).Count));
        string message = Assert.Single(Snackbars);
        Assert.Contains("„Abgeschlossen“", message, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Umschlag", "Erledigt")]
    [InlineData("Beileger", "Rückgängig")]
    public async Task DeletedJobIsExplainedWithoutItsName(string part, string action)
    {
        Jobs.Publish(Job(Secret, Part(label: "Umschlag"), Part(label: "Beileger", completed: Done)));
        IRenderedComponent<JobsPage> page = OpenPage();
        Jobs.Result = JobResult.NotFound;

        await Button(Row(page, "Offen", part), action).ClickAsync();

        string message = Assert.Single(Snackbars);
        Assert.Contains("gibt es nicht mehr", message, StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailedActionKeepsTheStateAndCanBeRepeated()
    {
        Jobs.Publish(Job(Secret, Part(label: "Umschlag")));
        IRenderedComponent<JobsPage> page = OpenPage();
        Jobs.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Button(Row(page, "Offen", "Umschlag"), "Erledigt").ClickAsync());
        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.False(Contains(Row(page, "Offen", "Umschlag"), "✓ Erledigt"));

        Jobs.RequestError = null;
        page.WaitForAssertion(() => Assert.False(Button(Row(page, "Offen", "Umschlag"), "Erledigt").HasAttribute("disabled")));
        await Button(Row(page, "Offen", "Umschlag"), "Erledigt").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(Rows(Open(page))));
    }

    [Theory]
    [InlineData(1, "mit 1 Teil ")]
    [InlineData(3, "mit 3 Teilen ")]
    public async Task DeletingAsksWithNameAndNumberOfParts(int count, string expected)
    {
        Job job = Job("4711", [.. Enumerable.Range(0, count).Select(_ => Part())]);
        Jobs.Publish(job);
        IRenderedComponent<JobsPage> page = OpenPage();

        await SelectAction(page, Row(page, "Offen", "Teil 1"), "Löschen");
        string question = Text(Dialog(page, DeleteTitle));
        Assert.Contains("„4711“", question, StringComparison.Ordinal);
        Assert.Contains(expected, question, StringComparison.Ordinal);
        Assert.Contains("endgültig", question, StringComparison.Ordinal);
        await Button(Dialog(page, DeleteTitle), "Abbrechen").ClickAsync();
        AssertClosed(page, DeleteTitle);
        Assert.Empty(Jobs.Deleted);

        await SelectAction(page, Row(page, "Offen", "Teil 1"), "Löschen");
        await Button(Dialog(page, DeleteTitle), "Löschen").ClickAsync();
        Assert.Equal(job.Id, Assert.Single(Jobs.Deleted));
        page.WaitForAssertion(() => Assert.Empty(Rows(Open(page))));
    }

    [Fact]
    public async Task FailedDeletionKeepsTheJob()
    {
        Jobs.Publish(Job(Secret));
        IRenderedComponent<JobsPage> page = OpenPage();
        await SelectAction(page, Row(page, "Offen", Secret), "Löschen");
        Jobs.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Button(Dialog(page, DeleteTitle), "Löschen").ClickAsync());

        Assert.DoesNotContain(Secret, error.ToString(), StringComparison.Ordinal);
        Row(page, "Offen", Secret);
    }

    [Theory]
    [InlineData(Breakpoint.Xs)]
    [InlineData(Breakpoint.Md)]
    public void NarrowWindowsShowCards(Breakpoint width)
    {
        Width = width;
        AddFoils(Foil("50", "Matt"));
        Jobs.Publish(Job("4711", Part(label: "Umschlag") with { Sides = 2 }, Part("10", "Weg")) with { Customer = "Müller", Urgency = JobUrgency.Rush, DueDate = new DateOnly(2027, 1, 1) });

        IRenderedComponent<JobsPage> page = OpenPage();

        page.WaitForAssertion(() => Assert.Equal(2, Cards(Open(page)).Count));
        Assert.Empty(Open(page).QuerySelectorAll("table"));
        IElement card = Cards(Open(page))[0];
        Assert.True(Contains(card, "Eilig", "01.01.2027", "überfällig", "4711 · Müller", "Umschlag", "50 Matt · 2 Seiten", "2.500 Bogen · 70 × 100 cm", "Erledigt"), Text(card));
        Assert.True(Contains(Cards(Open(page))[1], "10 Weg · 1 Seite", "gibt es nicht mehr"));
        Assert.NotNull(card.QuerySelector("button[aria-haspopup]"));
    }

    [Fact]
    public async Task ListFollowsTheWidthOfTheWindow()
    {
        Jobs.Publish(Job("4711"));
        IRenderedComponent<JobsPage> page = OpenPage();
        Row(page, "Offen", "4711");

        await ChangeWidth(page, Breakpoint.Sm);
        page.WaitForAssertion(() => Assert.Single(Cards(Open(page))));

        await ChangeWidth(page, Breakpoint.Xl);
        page.WaitForAssertion(() => Assert.Single(Rows(Open(page))));
    }

    [Fact]
    public void LongTextsBreak()
    {
        Jobs.Publish(Job(new string('W', 50), Part(label: new string('M', 50))) with { Customer = new string('Q', 100) });

        IRenderedComponent<JobsPage> page = OpenPage();

        IElement row = Row(page, "Offen", "W");
        foreach (char letter in "WMQ")
        {
            IElement text = row.QuerySelectorAll("*").Last(element => element.TextContent.Trim().StartsWith(new string(letter, 50), StringComparison.Ordinal));
            Assert.Contains("overflow-wrap: anywhere", text.GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);
        }
    }
}
