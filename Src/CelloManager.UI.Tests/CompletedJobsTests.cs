// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The list of the completed jobs.</summary>
public sealed class CompletedJobsTests : JobTestContext
{
    private static readonly DateTimeOffset Noon = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RowsNameTheDayOfThePartInTheTimeZoneOfTheBrowser()
    {
        AddFoils(Foil("30", "Glanz"));
        Jobs.Publish(Job("4698", Part(label: "Umschlag", completed: Noon.AddDays(-2)), Part(label: "Beileger", completed: Noon)) with { Customer = "Huber" });

        IRenderedComponent<JobsPage> page = OpenPage();

        IElement row = Row(page, "Abgeschlossen", "Beileger");
        Assert.True(Contains(row, "05.01.2027", "4698", "Huber", "50 Matt", "2.500 · 70 × 100 cm", "Rückgängig"), Text(row));
        Assert.True(Contains(Row(page, "Abgeschlossen", "Umschlag"), "03.01.2027"));
        Assert.DoesNotContain("gibt es nicht mehr", Text(Completed(page)), StringComparison.Ordinal);
        Assert.DoesNotContain("job-completed", row.ClassList);

        await row.QuerySelector("button[aria-haspopup]")!.ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("Löschen", Assert.Single(page.FindAll("[role=menuitem]")).TextContent.Trim()));
    }

    [Fact]
    public async Task ReopeningReturnsTheWholeJob()
    {
        Jobs.Publish(Job("4698", Part(label: "Umschlag", completed: Noon), Part(label: "Beileger", completed: Noon)));
        IRenderedComponent<JobsPage> page = OpenPage();

        await Button(Row(page, "Abgeschlossen", "Umschlag"), "Rückgängig").ClickAsync();

        page.WaitForAssertion(() => Assert.Empty(Rows(Completed(page))));
        Assert.False(Contains(Row(page, "Offen", "Umschlag"), "✓ Erledigt"));
        Assert.True(Contains(Row(page, "Offen", "Beileger"), "✓ Erledigt"));
    }

    [Fact]
    public async Task OlderJobsAreAddedInStepsOfFifty()
    {
        Jobs.Publish(Enumerable.Range(1, 120).Select(number => Job($"Nr{number}", Part(completed: Noon.AddMinutes(-number)))));
        IRenderedComponent<JobsPage> page = OpenPage();
        page.WaitForAssertion(() => Assert.Equal(50, Rows(Completed(page)).Count));
        Assert.True(Contains(Rows(Completed(page))[0], "Nr1"));

        await Button(Completed(page), "Ältere anzeigen").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(100, Rows(Completed(page)).Count));

        await Button(Completed(page), "Ältere anzeigen").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(120, Rows(Completed(page)).Count));
        Assert.DoesNotContain("Ältere anzeigen", Text(Completed(page)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChangesKeepTheShownNumberOfJobs()
    {
        List<Job> jobs = [.. Enumerable.Range(1, 120).Select(number => Job($"Nr{number}", Part(completed: Noon.AddMinutes(-number))))];
        Jobs.Publish(jobs);
        IRenderedComponent<JobsPage> page = OpenPage();
        page.WaitForAssertion(() => Assert.Equal(50, Rows(Completed(page)).Count));
        await Button(Completed(page), "Ältere anzeigen").ClickAsync();

        Jobs.Publish([Job("Neu", Part(completed: Noon)), .. jobs]);

        Row(page, "Abgeschlossen", "Neu");
        Assert.Equal(100, Rows(Completed(page)).Count);
    }

    [Fact]
    public async Task FailedLoadingIsExplainedAndCanBeRepeated()
    {
        Jobs.RequestError = new HttpRequestException("Server nicht erreichbar");
        Jobs.Publish(Job("4698", Part(completed: Noon)));
        IRenderedComponent<JobsPage> page = null!;
        ErrorMessage error = await ReportedError(() =>
                                                 {
                                                     page = OpenPage();
                                                     return Task.CompletedTask;
                                                 });
        Assert.Equal("Server nicht erreichbar", error.Message);
        page.WaitForAssertion(() => Assert.Contains("konnten nicht geladen werden", Text(Completed(page)), StringComparison.Ordinal));
        Assert.Null(Completed(page).QuerySelector("[role=progressbar]"));

        Jobs.RequestError = null;
        await Button(Completed(page), "Erneut laden").ClickAsync();

        Row(page, "Abgeschlossen", "4698");
        Assert.DoesNotContain("konnten nicht geladen werden", Text(Completed(page)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CompletedJobCanBeDeleted()
    {
        Job job = Job("4698", Part(completed: Noon));
        Jobs.Publish(job);
        IRenderedComponent<JobsPage> page = OpenPage();

        await SelectAction(page, Row(page, "Abgeschlossen", "4698"), "Löschen");
        await Button(Dialog(page, DeleteTitle), "Löschen").ClickAsync();

        Assert.Equal(job.Id, Assert.Single(Jobs.Deleted));
        page.WaitForAssertion(() => Assert.Empty(Rows(Completed(page))));
    }

    [Fact]
    public async Task ClosedPageLoadsNothing()
    {
        Jobs.Publish(Job("4698", Part(completed: Noon)));
        IRenderedComponent<JobsPage> page = OpenPage();
        Row(page, "Abgeschlossen", "4698");

        await DisposeComponentsAsync();
        int requests = Jobs.Requested.Count;
        Jobs.Publish();
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Equal(requests, Jobs.Requested.Count);
    }
}
