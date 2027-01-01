// ReSharper disable All

using System.Collections.Immutable;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using DynamicData;
using Flare.Components;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The dialog for a new or changed job.</summary>
public sealed class JobFormTests : JobTestContext
{
    private const string Secret = "Geheim";
    private static readonly DateTimeOffset Done = new(2027, 1, 7, 9, 0, 0, TimeSpan.Zero);

    public JobFormTests() => AddFoils(Foil("50", "Matt"), Foil("30", "Glanz"), Foil("25", "Matt"));

    [Fact]
    public async Task NewJobIsSavedAndClosesTheDialog()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        Assert.Single(Parts(page, NewTitle));
        Assert.True(Radio(Dialog(page, NewTitle), "Normal").HasAttribute("checked"));
        Assert.True(Radio(Parts(page, NewTitle)[0], "1").HasAttribute("checked"));
        AssertSave(page, NewTitle, false);

        await Enter(page, NewTitle, "Nummer oder Name", "  4711 ");
        await Enter(page, NewTitle, "Kunde (freiwillig)", "   ");
        await Enter(page, NewTitle, "Liefertermin", "2026-12-31");
        await Radio(Dialog(page, NewTitle), "Dringend").ChangeAsync(true);
        await EnterPart(page, NewTitle, 0, "50", "Matt");
        await Radio(Parts(page, NewTitle)[0], "2").ChangeAsync(true);
        await Save(page, NewTitle);

        AssertClosed(page, NewTitle);
        SaveJobRequest request = Assert.Single(Jobs.Created);
        Assert.Empty(request.BasedOn);
        Assert.Equal(("4711", null, new DateOnly(2026, 12, 31), JobUrgency.Urgent), (request.Job.Name, request.Job.Customer, request.Job.DueDate, request.Job.Urgency));
        JobPart part = Assert.Single(request.Job.Parts);
        Assert.Equal((null, "50", "Matt", 2, 48.7m, 33m, 2500), (part.Label, part.FoilName.Value, part.FoilCategory.Value, part.Sides, part.Width, part.Length, part.Sheets));
        Row(page, "Offen", "4711");
        Assert.Empty(Snackbars);
    }

    [Fact]
    public async Task BrowserSelectsTheNumbersOfAPartOnFocus()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();

        await SelectOnFocusAssert.BrowserSelects(JSInterop, Dialog(page, NewTitle).QuerySelectorAll("input[type=number]"), 3);
    }

    [Fact]
    public async Task CancellingDiscardsTheInput()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await Enter(page, NewTitle, "Nummer oder Name", "4711");

        await Button(Dialog(page, NewTitle), "Abbrechen").ClickAsync();
        AssertClosed(page, NewTitle);
        await OpenNewDialog(page);

        Assert.Equal(string.Empty, Field(page, Dialog(page, NewTitle), "Nummer oder Name").GetAttribute("value") ?? string.Empty);
        Assert.Empty(Jobs.Created);
    }

    [Fact]
    public async Task EmptyRequiredFieldsLockSavingWithoutAnExplanation()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await EnterAll(page);
        AssertSave(page, NewTitle, true);

        foreach ((string label, string valid) in new[] { ("Nummer oder Name", "4711"), ("Liefertermin", "2027-01-08"), ("Breite, quer zur Folie", "70"), ("Länge, entlang der Folie", "100"), ("Bogenzahl", "1") })
        {
            await Enter(page, NewTitle, label, string.Empty);
            AssertSave(page, NewTitle, false);
            Assert.Empty(Dialog(page, NewTitle).QuerySelectorAll("[aria-invalid=true]"));
            await Enter(page, NewTitle, label, valid);
            AssertSave(page, NewTitle, true);
        }

        await Select(page, 0, null);
        AssertSave(page, NewTitle, false);
    }

    [Theory]
    [InlineData("Breite, quer zur Folie", "0.9", "Der Wert muss zwischen 1 und 200 liegen.")]
    [InlineData("Länge, entlang der Folie", "200.1", "Der Wert muss zwischen 1 und 200 liegen.")]
    [InlineData("Breite, quer zur Folie", "48.75", "Es ist höchstens eine Nachkommastelle erlaubt.")]
    [InlineData("Bogenzahl", "0", "Der Wert muss zwischen 1 und 1.000.000 liegen.")]
    [InlineData("Bogenzahl", "1000001", "Der Wert muss zwischen 1 und 1.000.000 liegen.")]
    public async Task InvalidNumbersAreExplainedAtTheField(string label, string value, string message)
        => await AssertExplained(label, value, message);

    [Theory]
    [InlineData("Nummer oder Name", 50)]
    [InlineData("Kunde (freiwillig)", 100)]
    [InlineData("Bezeichnung (freiwillig)", 50)]
    public async Task TooLongTextsAreExplainedAtTheField(string label, int limit)
        => await AssertExplained(label, new string('x', limit + 1), $"Es sind höchstens {limit} Zeichen erlaubt.");

    [Fact]
    public async Task PartsCanBeAddedAndRemovedButNeverTheLastOne()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        Assert.True(Button(Parts(page, NewTitle)[0], "Entfernen").HasAttribute("disabled"));
        for (int count = 2; count <= 20; count++)
        {
            await Button(Dialog(page, NewTitle), "Teil hinzufügen").ClickAsync();
            page.WaitForAssertion(() => Assert.Equal(count, Parts(page, NewTitle).Count));
        }

        page.WaitForAssertion(() => Assert.True(Button(Dialog(page, NewTitle), "Teil hinzufügen").HasAttribute("disabled")));
        await Field(page, Parts(page, NewTitle)[1], "Bezeichnung (freiwillig)").InputAsync("Zweites");

        await Button(Parts(page, NewTitle)[0], "Entfernen").ClickAsync();

        page.WaitForAssertion(() => Assert.Equal(19, Parts(page, NewTitle).Count));
        Assert.Equal("Teil 1", Parts(page, NewTitle)[0].GetAttribute("aria-label"));
        Assert.Equal("Zweites", Field(page, Parts(page, NewTitle)[0], "Bezeichnung (freiwillig)").GetAttribute("value"));
        page.WaitForAssertion(() => Assert.False(Button(Dialog(page, NewTitle), "Teil hinzufügen").HasAttribute("disabled")));
    }

    [Fact]
    public async Task FoilsAreSearchableAndSortedLikeTheFoilView()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();

        IRenderedComponent<FlareSelect<FoilOption>> select = page.FindComponent<FlareSelect<FoilOption>>();

        Assert.True(select.Instance.Searchable);
        Assert.Equal(["30 Glanz", "50 Matt", "25 Matt"], select.Instance.Items!.Select(foil => select.Instance.ItemLabel!(foil)));
    }

    [Fact]
    public async Task WithoutFoilsTheFormRefersToTheEditor()
    {
        Spools.Spools.Clear();
        IRenderedComponent<JobsPage> page = await OpenNew();

        page.WaitForAssertion(() => Assert.Equal("editor", Dialog(page, NewTitle).QuerySelector("a")?.GetAttribute("href")));
        Assert.Contains("Es gibt noch keine Folien.", Text(Dialog(page, NewTitle)), StringComparison.Ordinal);
        AssertSave(page, NewTitle, false);
    }

    [Fact]
    public async Task DeletedFoilStaysSelectedAndDoesNotPreventSaving()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await EnterAll(page);

        Spools.Spools.Remove(SpoolData.CreateId(SpoolName.From("50"), SpoolCategory.From("Matt")));

        page.WaitForAssertion(() => Assert.Contains("Diese Folie gibt es nicht mehr.", Text(Parts(page, NewTitle)[0]), StringComparison.Ordinal));
        Assert.Contains("50 Matt", Parts(page, NewTitle)[0].InnerHtml, StringComparison.Ordinal);
        await Save(page, NewTitle);
        Assert.Equal("50", Assert.Single(Jobs.Created).Job.Parts[0].FoilName.Value);
    }

    [Fact]
    public async Task OpenJobIsChangedOnTheBasisOfItsVersion()
    {
        Job job = Job("4711", Part(label: "Umschlag"), Part("30", "Glanz")) with { Customer = "Müller", Urgency = JobUrgency.Rush };
        IRenderedComponent<JobsPage> page = await OpenEdit(job);
        Assert.Equal("4711", Field(page, Dialog(page, EditTitle), "Nummer oder Name").GetAttribute("value"));
        Assert.Equal("Müller", Field(page, Dialog(page, EditTitle), "Kunde (freiwillig)").GetAttribute("value"));
        Assert.Equal("2027-01-15", Field(page, Dialog(page, EditTitle), "Liefertermin").GetAttribute("value"));
        Assert.True(Radio(Dialog(page, EditTitle), "Eilig").HasAttribute("checked"));

        await Enter(page, EditTitle, "Nummer oder Name", "4712");
        await Save(page, EditTitle);

        AssertClosed(page, EditTitle);
        Assert.Empty(Jobs.Created);
        SaveJobRequest request = Assert.Single(Jobs.Updated);
        Assert.Equal([job.Version], request.BasedOn);
        Assert.NotEqual(job.Version, request.Job.Version);
        Assert.Equal(job with { Name = "4712", Version = request.Job.Version, Parts = request.Job.Parts }, request.Job);
        Assert.Equal<JobPart>(job.Parts, request.Job.Parts);
    }

    [Fact]
    public async Task CompletedPartsAreShownButLocked()
    {
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", Part(label: "Fertig", completed: Done), Part()));

        IElement part = Parts(page, EditTitle)[0];
        Assert.Contains("✓ Erledigt", Text(part), StringComparison.Ordinal);
        Assert.Equal("Fertig", Field(page, part, "Bezeichnung (freiwillig)").GetAttribute("value"));
        foreach (string label in new[] { "Bezeichnung (freiwillig)", "Breite, quer zur Folie", "Länge, entlang der Folie", "Bogenzahl" })
        {
            Assert.True(Field(page, part, label).HasAttribute("disabled"), label);
        }

        Assert.True(Radio(part, "2").HasAttribute("disabled"));
        Assert.True(page.FindComponents<FlareSelect<FoilOption>>()[0].Instance.Disabled);
        Assert.True(Button(part, "Entfernen").HasAttribute("disabled"));
        Assert.False(Button(Parts(page, EditTitle)[1], "Entfernen").HasAttribute("disabled"));
        Assert.DoesNotContain("Mit dem Speichern", Text(Dialog(page, EditTitle)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemovingTheLastOpenPartAnnouncesTheCompletion()
    {
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711", Part(completed: Done), Part()));

        await Button(Parts(page, EditTitle)[1], "Entfernen").ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("Mit dem Speichern ist der Auftrag abgeschlossen.", Text(Dialog(page, EditTitle)), StringComparison.Ordinal));
        await Save(page, EditTitle);
        AssertClosed(page, EditTitle);
        Assert.Contains("„Abgeschlossen“", Assert.Single(Snackbars), StringComparison.Ordinal);
        Row(page, "Abgeschlossen", "4711");
    }

    [Theory]
    [InlineData(JobOutcome.NotFound, "gibt es nicht mehr")]
    [InlineData(JobOutcome.Changed, "inzwischen geändert")]
    [InlineData(JobOutcome.AlreadyCompleted, "inzwischen abgeschlossen")]
    [InlineData(JobOutcome.Invalid, "Der Grund.")]
    public async Task RejectionIsExplainedAndKeepsTheInput(JobOutcome outcome, string expected)
    {
        IRenderedComponent<JobsPage> page = await OpenEdit(Job("4711"));
        await Enter(page, EditTitle, "Nummer oder Name", Secret);
        Jobs.Result = new JobResult(outcome, outcome == JobOutcome.Invalid ? "Der Grund." : null);

        await Save(page, EditTitle);

        page.WaitForAssertion(() => Assert.Contains(expected, Text(Dialog(page, EditTitle)), StringComparison.Ordinal));
        Assert.Equal(Secret, Field(page, Dialog(page, EditTitle), "Nummer oder Name").GetAttribute("value"));
        Assert.Empty(Snackbars);
    }

    [Fact]
    public async Task FailedSavingKeepsTheInputAndTheNextAttemptKnowsTheFirstOne()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await EnterAll(page, Secret);
        Jobs.LoseAnswer = true;

        ErrorMessage error = await ReportedError(() => Save(page, NewTitle));
        Assert.DoesNotContain(Secret, error.ToString(), StringComparison.Ordinal);
        Assert.Equal(Secret, Field(page, Dialog(page, NewTitle), "Nummer oder Name").GetAttribute("value"));

        Jobs.LoseAnswer = false;
        await Save(page, NewTitle);

        AssertClosed(page, NewTitle);
        Assert.Equal(2, Jobs.Created.Count);
        Assert.Equal(Jobs.Created[0].Job.Id, Jobs.Created[1].Job.Id);
        Assert.Equal([Jobs.Created[0].Job.Version], Jobs.Created[1].BasedOn);
        Assert.Single(Jobs.Stored);
    }

    [Fact]
    public async Task SecondClickWhileSavingSendsNothing()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await EnterAll(page);
        Jobs.SaveGate = new TaskCompletionSource();

        Task first = Button(Dialog(page, NewTitle), "Speichern").ClickAsync();
        AssertSave(page, NewTitle, false);
        Jobs.SaveGate.SetResult();
        await first;

        AssertClosed(page, NewTitle);
        Assert.Single(Jobs.Created);
    }

    [Fact]
    public async Task LateAnswerDoesNotCloseTheNextDialog()
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await EnterAll(page);
        Jobs.SaveGate = new TaskCompletionSource();
        Task saving = Button(Dialog(page, NewTitle), "Speichern").ClickAsync();
        await Button(Dialog(page, NewTitle), "Abbrechen").ClickAsync();
        AssertClosed(page, NewTitle);
        await OpenNewDialog(page);

        Jobs.SaveGate.SetResult();
        await saving;
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.NotNull(FindDialog(page, NewTitle));
    }

    private async Task<IRenderedComponent<JobsPage>> OpenNew()
    {
        Jobs.Publish();
        IRenderedComponent<JobsPage> page = OpenPage();
        await OpenNewDialog(page);
        return page;
    }

    private static async Task OpenNewDialog(IRenderedComponent<JobsPage> page)
    {
        await page.FindAll("button").First(button => button.TextContent.Trim() == NewTitle).ClickAsync();
        Dialog(page, NewTitle);
        page.WaitForAssertion(() => Assert.NotEmpty(Parts(page, NewTitle)));
    }

    private async Task<IRenderedComponent<JobsPage>> OpenEdit(Job job)
    {
        Jobs.Publish(job);
        IRenderedComponent<JobsPage> page = OpenPage();
        page.WaitForAssertion(() => Assert.NotEmpty(Rows(Open(page))));
        await SelectAction(page, Rows(Open(page))[0], "Bearbeiten");
        Dialog(page, EditTitle);
        return page;
    }

    private static IReadOnlyList<IElement> Parts(IRenderedComponent<JobsPage> page, string title)
        => [.. Dialog(page, title).QuerySelectorAll("[role=group][aria-label^='Teil ']")];

    private static async Task Enter(IRenderedComponent<JobsPage> page, string title, string label, string value)
        => await Field(page, Dialog(page, title), label).InputAsync(value);

    private async Task EnterAll(IRenderedComponent<JobsPage> page, string name = "4711")
    {
        await Enter(page, NewTitle, "Nummer oder Name", name);
        await Enter(page, NewTitle, "Liefertermin", "2027-01-08");
        await EnterPart(page, NewTitle, 0, "50", "Matt");
    }

    private static async Task EnterPart(IRenderedComponent<JobsPage> page, string title, int index, string foil, string category)
    {
        await Select(page, index, new FoilOption(SpoolName.From(foil), SpoolCategory.From(category)));
        await Field(page, Parts(page, title)[index], "Breite, quer zur Folie").InputAsync("48.7");
        await Field(page, Parts(page, title)[index], "Länge, entlang der Folie").InputAsync("33");
        await Field(page, Parts(page, title)[index], "Bogenzahl").InputAsync("2500");
    }

    private static Task Select(IRenderedComponent<JobsPage> page, int index, FoilOption? foil)
        => page.InvokeAsync(() => page.FindComponents<FlareSelect<FoilOption>>()[index].Instance.ValueChanged.InvokeAsync(foil));

    private static async Task Save(IRenderedComponent<JobsPage> page, string title)
    {
        AssertSave(page, title, true);
        await Button(Dialog(page, title), "Speichern").ClickAsync();
    }

    private static void AssertSave(IRenderedComponent<JobsPage> page, string title, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Dialog(page, title), "Speichern").HasAttribute("disabled")));

    private async Task AssertExplained(string label, string value, string message)
    {
        IRenderedComponent<JobsPage> page = await OpenNew();
        await EnterAll(page);

        await Enter(page, NewTitle, label, value);

        AssertSave(page, NewTitle, false);
        page.WaitForAssertion(() => Assert.Contains(message, Text(Dialog(page, NewTitle)), StringComparison.Ordinal));
    }
}
