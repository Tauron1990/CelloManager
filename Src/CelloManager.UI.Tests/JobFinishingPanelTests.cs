// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The types of finishing in the options.</summary>
public sealed class JobFinishingPanelTests : FeedbackTestContext
{
    private const string Hint = "Diese Einträge stehen bei jedem Teil eines Auftrags zur Wahl.";
    private const string Add = "Eintrag hinzufügen";
    private const string Save = "Speichern";
    private const string SavedMessage = "Die Weiterverarbeitung wurde gespeichert.";
    private const string TooLong = "Es sind höchstens 50 Zeichen erlaubt.";
    private const string Duplicate = "Diesen Eintrag gibt es schon.";

    [Fact]
    public void EmptyListStandsBelowTheRetentionOfJobs()
    {
        IRenderedComponent<Options> page = OpenPage();

        IElement frame = Frame(page);

        List<IElement> frames = [.. frame.ParentElement!.Children];
        Assert.Contains("Aufbewahrung von Aufträgen", frames[frames.IndexOf(frame) - 1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Weiterverarbeitung", frame.TextContent, StringComparison.Ordinal);
        Assert.Contains("Änderungen gelten nicht für Teile, die schon gespeichert sind.", frame.TextContent, StringComparison.Ordinal);
        AssertEntries(page);
    }

    [Fact]
    public async Task AddedRenamedMovedAndRemovedEntriesAreSavedTogether()
    {
        IRenderedComponent<Options> page = OpenPage("A", "B", "C");
        await Enter(page, 0, "Arbeit A");
        await Click(page, "Arbeit A nach unten");
        await Click(page, "C nach oben");
        await Click(page, "B entfernen");
        await Button(Frame(page), Add).ClickAsync();
        await Enter(page, 2, "  Arbeit D ");
        AssertEntries(page, "C", "Arbeit A", "  Arbeit D ");
        Assert.Empty(Jobs.SavedFinishing);

        await ClickSave(page);

        Assert.Equal(["C", "Arbeit A", "Arbeit D"], Assert.Single(Jobs.SavedFinishing).Entries);
        AssertEntries(page, "C", "Arbeit A", "Arbeit D");
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));

        await Click(page, "Arbeit D nach oben");
        page.WaitForAssertion(() => Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
        AssertEntries(page, "C", "Arbeit D", "Arbeit A");
    }

    [Fact]
    public async Task FirstAndLastEntryCannotBeMovedOutOfTheList()
    {
        IRenderedComponent<Options> page = OpenPage("A", "B");

        AssertDisabled(page, "A nach oben", true);
        AssertDisabled(page, "A nach unten", false);
        AssertDisabled(page, "B nach oben", false);
        AssertDisabled(page, "B nach unten", true);

        await Click(page, "A nach unten");
        AssertDisabled(page, "A nach oben", false);
        AssertDisabled(page, "A nach unten", true);

        await Click(page, "A entfernen");
        AssertDisabled(page, "B nach oben", true);
        AssertDisabled(page, "B nach unten", true);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyEntryLocksSavingWithoutAnExplanation(string empty)
    {
        IRenderedComponent<Options> page = OpenPage("A");
        await Button(Frame(page), Add).ClickAsync();
        await Enter(page, 1, empty);
        await Button(Frame(page), Add).ClickAsync();

        AssertSave(page, false);
        Assert.Empty(Frame(page).QuerySelectorAll("[aria-invalid=true]"));
        Assert.Equal(2, Frame(page).QuerySelectorAll("button[aria-label='Neuen Eintrag entfernen']").Length);

        await Enter(page, 1, "B");
        AssertSave(page, false);
        await Enter(page, 2, "C");
        AssertSave(page, true);
    }

    [Fact]
    public async Task TooLongEntryIsExplainedAtTheField()
    {
        IRenderedComponent<Options> page = OpenPage("A", "B");

        await Enter(page, 1, new string('x', 51));

        AssertSave(page, false);
        page.WaitForAssertion(() => Assert.Equal([false, true], Invalid(page)));
        Assert.Contains(TooLong, Frame(page).TextContent, StringComparison.Ordinal);

        await Enter(page, 1, $" {new string('x', 50)} ");
        AssertSave(page, true);
        page.WaitForAssertion(() => Assert.Equal([false, false], Invalid(page)));
    }

    [Fact]
    public async Task DuplicatesAreExplainedAtTheirFields()
    {
        IRenderedComponent<Options> page = OpenPage("Arbeit A", "B", "C");

        await Enter(page, 2, " ARBEIT a ");

        AssertSave(page, false);
        page.WaitForAssertion(() => Assert.Equal([true, false, true], Invalid(page)));
        Assert.Contains(Duplicate, Frame(page).TextContent, StringComparison.Ordinal);

        await Click(page, "Arbeit A entfernen");
        AssertSave(page, true);
        page.WaitForAssertion(() => Assert.Equal([false, false], Invalid(page)));
    }

    [Fact]
    public async Task AtMostThirtyEntriesCanBeAdded()
    {
        IRenderedComponent<Options> page = OpenPage([.. Enumerable.Range(1, 29).Select(number => $"Arbeit {number}")]);

        await Button(Frame(page), Add).ClickAsync();

        page.WaitForAssertion(() => Assert.True(Button(Frame(page), Add).HasAttribute("disabled")));
        await Click(page, "Arbeit 1 entfernen");
        page.WaitForAssertion(() => Assert.False(Button(Frame(page), Add).HasAttribute("disabled")));
    }

    [Fact]
    public async Task AllEntriesCanBeRemoved()
    {
        IRenderedComponent<Options> page = OpenPage("A");
        await Click(page, "A entfernen");

        await ClickSave(page);

        Assert.Empty(Assert.Single(Jobs.SavedFinishing).Entries);
    }

    [Fact]
    public void NothingCanBeChangedBeforeTheServerHasAnswered()
    {
        Jobs.SendsFinishing = false;

        IRenderedComponent<Options> page = OpenPage();

        Assert.True(Button(Frame(page), Add).HasAttribute("disabled"));
        AssertSave(page, false);
    }

    [Fact]
    public async Task RejectionIsShownAndKeepsTheInput()
    {
        IRenderedComponent<Options> page = OpenPage("A");
        await Enter(page, 0, "B");
        Jobs.FinishingRejection = new ErrorMessage("Weiterverarbeitung", "Der Server lehnt das ab.");

        await ClickSave(page);

        page.WaitForAssertion(() => Assert.Contains("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal);
        AssertEntries(page, "B");

        Jobs.FinishingRejection = null;
        await ClickSave(page);
        page.WaitForAssertion(() => Assert.DoesNotContain("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Single(Jobs.SavedFinishing);
    }

    [Fact]
    public async Task FailedRequestIsReportedAndKeepsTheInput()
    {
        IRenderedComponent<Options> page = OpenPage("A");
        await Enter(page, 0, "Geheim");
        Jobs.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => ClickSave(page));

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.DoesNotContain("Geheim", error.ToString(), StringComparison.Ordinal);
        AssertEntries(page, "Geheim");
        Jobs.RequestError = null;
        await ClickSave(page);
        Assert.Equal(["Geheim"], Assert.Single(Jobs.SavedFinishing).Entries);
    }

    [Fact]
    public async Task ChangesFromOtherBrowsersAppearUnlessThereIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage("A", "B");
        Publish("A", "B", "C");
        AssertEntries(page, "A", "B", "C");

        await Click(page, "A nach unten");
        Publish("X");
        await Task.Delay(50, TestContext.Current.CancellationToken);
        AssertEntries(page, "B", "A", "C");

        await ClickSave(page);
        Assert.Equal(["B", "A", "C"], Assert.Single(Jobs.SavedFinishing).Entries);
        Publish("X");
        AssertEntries(page, "X");
    }

    [Fact]
    public async Task AddedEmptyEntrySurvivesAChangeFromAnotherBrowser()
    {
        IRenderedComponent<Options> page = OpenPage("A");
        await Button(Frame(page), Add).ClickAsync();

        Publish("X");
        await Task.Delay(50, TestContext.Current.CancellationToken);

        AssertEntries(page, "A", string.Empty);
    }

    private IRenderedComponent<Options> OpenPage(params string[] entries)
    {
        Publish(entries);
        IRenderedComponent<Options> page = Render<Options>(parameters => parameters.Add(options => options.Tab, "cellomanager"));
        AssertEntries(page, entries);
        return page;
    }

    private void Publish(params string[] entries) => Jobs.CurrentFinishing.OnNext(new FinishingList([.. entries]));

    private static IElement Frame(IRenderedComponent<Options> page)
        => Assert.Single(page.FindAll("[role=tabpanel] > .flare-paper"), frame => frame.TextContent.Contains(Hint, StringComparison.Ordinal));

    private static IReadOnlyList<IElement> Fields(IRenderedComponent<Options> page) => [.. Frame(page).QuerySelectorAll("input")];

    private static IEnumerable<bool> Invalid(IRenderedComponent<Options> page) => Fields(page).Select(field => field.GetAttribute("aria-invalid") == "true");

    private static void AssertEntries(IRenderedComponent<Options> page, params string[] expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, Fields(page).Select(field => field.GetAttribute("value") ?? string.Empty)));

    private static Task Enter(IRenderedComponent<Options> page, int index, string text) => Fields(page)[index].InputAsync(text);

    private static IElement Action(IRenderedComponent<Options> page, string label)
        => Assert.Single(Frame(page).QuerySelectorAll("button"), button => button.GetAttribute("aria-label") == label);

    private static async Task Click(IRenderedComponent<Options> page, string label)
    {
        AssertDisabled(page, label, false);
        await Action(page, label).ClickAsync();
    }

    private static void AssertDisabled(IRenderedComponent<Options> page, string label, bool expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, Action(page, label).HasAttribute("disabled")));

    private static async Task ClickSave(IRenderedComponent<Options> page)
    {
        AssertSave(page, true);
        await Button(Frame(page), Save).ClickAsync();
    }

    private static void AssertSave(IRenderedComponent<Options> page, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Frame(page), Save).HasAttribute("disabled")));
}
