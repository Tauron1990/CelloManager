// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class OrderLevelSettingsTests : EditorTestContext
{
    private const string Title = "Bestellstufen";
    private const string MinNeed = "Ab Bedarf";
    private const string Missing = "Bestellen ab fehlenden";
    private const string Add = "Stufe hinzufügen";
    private const string Save = "Speichern";
    private const string Defaults = "Standardwerte";
    private const string SavedMessage = "Die Bestellstufen wurden gespeichert.";
    private const string OutOfRange = "Der Wert muss zwischen 1 und 32766 liegen.";
    private const string Duplicate = "Diese Stufe gibt es schon.";

    [Fact]
    public void LevelsAreShownInAFrameAboveTheOrderMail()
    {
        Levels.Current.OnNext(Create((1, 2), (5, 4)));

        IRenderedComponent<Options> page = OpenPage();

        AssertRows(page, "1:2", "5:4");
        string text = Panel(page).TextContent;
        Assert.InRange(text.IndexOf(Title, StringComparison.Ordinal), 0, text.IndexOf("Bestell-E-Mail", StringComparison.Ordinal));
        Assert.DoesNotContain("Bestell-E-Mail", Frame(page).TextContent, StringComparison.Ordinal);
    }

    /// <summary>Two fields for each of the four levels, then those of the undo time, of both retention times and of the surcharge for waste.</summary>
    [Fact]
    public async Task BrowserSelectsEveryNumberOfTheTabOnFocus()
    {
        IRenderedComponent<Options> page = OpenPage();

        await SelectOnFocusAssert.BrowserSelects(JSInterop, Panel(page).QuerySelectorAll("input[type=number]"), 12);
    }

    [Fact]
    public void FirstLevelStaysAndOnlyItsMissingAmountCanBeChanged()
    {
        IRenderedComponent<Options> page = OpenPage();

        Assert.Equal([true, false, false, false], Fields(page, MinNeed).Select(field => field.HasAttribute("disabled")));
        Assert.All(Fields(page, Missing), field => Assert.False(field.HasAttribute("disabled")));
        Assert.Equal(["Stufe ab Bedarf 3 entfernen", "Stufe ab Bedarf 7 entfernen", "Stufe ab Bedarf 10 entfernen"], RemoveButtons(page).Select(button => button.GetAttribute("aria-label")));
    }

    [Fact]
    public async Task ChangedAddedAndRemovedLevelsAreSavedSorted()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Input(page, Missing, 0, "3");
        await RemoveButtons(page)[1].ClickAsync();
        await Click(page, Add);
        await Input(page, MinNeed, 3, "5");
        await Input(page, Missing, 3, "4");
        Assert.Empty(Levels.Saved);

        await Click(page, Save);

        Assert.Equal(Create((1, 3), (3, 2), (5, 4), (10, 5)).Levels, Assert.Single(Levels.Saved).Levels.OrderBy(level => level.MinNeed));
        AssertRows(page, "1:3", "3:2", "5:4", "10:5");
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(MinNeed, 1, "0", OutOfRange)]
    [InlineData(MinNeed, 1, "-3", OutOfRange)]
    [InlineData(MinNeed, 1, "32767", OutOfRange)]
    [InlineData(MinNeed, 1, "", "Bitte einen Wert eingeben.")]
    [InlineData(MinNeed, 1, "1", Duplicate)]
    [InlineData(MinNeed, 1, "7", Duplicate)]
    [InlineData(Missing, 0, "0", OutOfRange)]
    [InlineData(Missing, 2, "32767", OutOfRange)]
    [InlineData(Missing, 2, "", "Bitte einen Wert eingeben.")]
    public async Task InvalidValueIsExplainedAtTheFieldAndCannotBeSaved(string label, int row, string invalid, string message)
    {
        IRenderedComponent<Options> page = OpenPage();

        await Input(page, label, row, invalid);

        AssertDisabled(page, Save, true);
        page.WaitForAssertion(() =>
                              {
                                  Assert.Equal("true", Fields(page, label)[row].GetAttribute("aria-invalid"));
                                  Assert.Contains(message, Frame(page).TextContent, StringComparison.Ordinal);
                              });

        await Input(page, label, row, "4");
        AssertDisabled(page, Save, false);
        page.WaitForAssertion(() => Assert.DoesNotContain(message, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task HighestValuesCanBeSaved()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Input(page, MinNeed, 3, "32766");
        await Input(page, Missing, 3, "32766");

        await Click(page, Save);

        Assert.Equal(new OrderLevel(32766, 32766), Assert.Single(Levels.Saved).Levels[^1]);
    }

    [Fact]
    public async Task RemovingTheOtherLevelSolvesADuplicate()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Input(page, MinNeed, 1, "7");
        AssertDisabled(page, Save, true);

        await RemoveButtons(page)[1].ClickAsync();

        AssertRows(page, "1:1", "7:2", "10:5");
        AssertDisabled(page, Save, false);
        page.WaitForAssertion(() => Assert.DoesNotContain(Duplicate, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AddedLevelMustBeFilledInOrRemoved()
    {
        IRenderedComponent<Options> page = OpenPage();

        await Click(page, Add);

        AssertRows(page, "1:1", "3:2", "7:3", "10:5", ":");
        AssertDisabled(page, Save, true);
        await RemoveButtons(page).Single(button => button.GetAttribute("aria-label") == "Neue Stufe entfernen").ClickAsync();
        AssertRows(page, "1:1", "3:2", "7:3", "10:5");
        AssertDisabled(page, Save, false);
    }

    [Fact]
    public async Task RemoveButtonNamesTheEnteredLevel()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Click(page, Add);

        await Input(page, MinNeed, 4, "12");

        page.WaitForAssertion(() => Assert.Equal("Stufe ab Bedarf 12 entfernen", RemoveButtons(page)[^1].GetAttribute("aria-label")));
    }

    [Fact]
    public async Task SuccessMessageDisappearsWithTheNextChange()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Click(page, Save);
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));

        await Click(page, Defaults);

        page.WaitForAssertion(() => Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AtMostTwentyLevelsCanBeAdded()
    {
        Levels.Current.OnNext(Create([.. Enumerable.Range(1, 19).Select(number => (number, 1))]));
        IRenderedComponent<Options> page = OpenPage();

        await Click(page, Add);

        AssertDisabled(page, Add, true);
        await RemoveButtons(page)[0].ClickAsync();
        AssertDisabled(page, Add, false);
    }

    [Fact]
    public async Task DefaultsAreEnteredButNotSaved()
    {
        Levels.Current.OnNext(Create((1, 9), (4, 8)));
        IRenderedComponent<Options> page = OpenPage();

        await Click(page, Defaults);

        AssertRows(page, "1:1", "3:2", "7:3", "10:5");
        Assert.Empty(Levels.Saved);

        await Click(page, Save);
        Assert.Equal(Create((1, 1), (3, 2), (7, 3), (10, 5)).Levels, Assert.Single(Levels.Saved).Levels);
    }

    [Fact]
    public void NothingCanBeChangedBeforeTheServerHasAnswered()
    {
        Levels.IsConnected = false;

        IRenderedComponent<Options> page = OpenPage();

        Assert.All([Add, Save, Defaults], button => AssertDisabled(page, button, true));
        Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RejectionIsShownAndKeepsTheInput()
    {
        Levels.Rejection = new ErrorMessage(Title, "Der Server lehnt das ab.");
        IRenderedComponent<Options> page = OpenPage();
        await Input(page, Missing, 1, "9");

        await Click(page, Save);

        page.WaitForAssertion(() => Assert.Contains("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal);
        AssertRows(page, "1:1", "3:9", "7:3", "10:5");

        Levels.Rejection = null;
        await Click(page, Save);
        page.WaitForAssertion(() => Assert.DoesNotContain("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Single(Levels.Saved);
    }

    [Fact]
    public async Task FailedRequestIsReportedAndCanBeRepeated()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Input(page, Missing, 1, "9");
        Levels.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Click(page, Save));

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertRows(page, "1:1", "3:9", "7:3", "10:5");
        Levels.RequestError = null;
        await Click(page, Save);
        Assert.Equal(new OrderLevel(3, 9), Assert.Single(Levels.Saved).Levels[1]);
    }

    [Fact]
    public async Task ChangesFromOtherClientsAppearUnlessThereIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage();

        Levels.Current.OnNext(Create((1, 4)));
        AssertRows(page, "1:4");

        await Input(page, Missing, 0, "6");
        Levels.Current.OnNext(Create((1, 1), (8, 2)));
        await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);
        AssertRows(page, "1:6");

        await Click(page, Save);
        Assert.Equal(Create((1, 6)).Levels, Assert.Single(Levels.Saved).Levels);

        Levels.Current.OnNext(Create((1, 1), (8, 2)));
        AssertRows(page, "1:1", "8:2");
    }

    /// <summary>An empty field has no value to compare, but is unsaved input as well.</summary>
    [Fact]
    public async Task AddedEmptyLevelSurvivesAChangeFromAnotherClient()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Click(page, Add);

        Levels.Current.OnNext(Create((1, 4)));
        await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);

        AssertRows(page, "1:1", "3:2", "7:3", "10:5", ":");
    }

    private static OrderLevelSettings Create(params (int MinNeed, int Missing)[] levels)
        => new([.. levels.Select(level => new OrderLevel(level.MinNeed, level.Missing))]);

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "cellomanager"));

    private static IElement Panel(IRenderedComponent<Options> page)
        => page.Find($"[role=tabpanel][aria-labelledby='{page.FindAll("[role=tab]").Single(tab => tab.TextContent.Trim() == "Cello Manager").Id}']");

    /// <summary>The frame of the levels, which has a button "Speichern" like the frame of the order mail.</summary>
    private static IElement Frame(IRenderedComponent<Options> page)
        => Assert.Single(Panel(page).Children, frame => frame.TextContent.Contains(Title, StringComparison.Ordinal));

    private static IElement[] Fields(IRenderedComponent<Options> page, string label)
        =>
        [
            .. Frame(page).QuerySelectorAll("label[for]")
                          .Where(candidate => candidate.TextContent.Trim().TrimEnd('*').Trim() == label)
                          .Select(candidate => page.Find($"[id='{candidate.GetAttribute("for")}']")),
        ];

    private static IElement[] RemoveButtons(IRenderedComponent<Options> page) => [.. Frame(page).QuerySelectorAll("button[aria-label$=' entfernen']")];

    private static Task Input(IRenderedComponent<Options> page, string label, int row, string value) => Fields(page, label)[row].InputAsync(value);

    private static async Task Click(IRenderedComponent<Options> page, string button)
    {
        AssertDisabled(page, button, false);
        await Button(Frame(page), button).ClickAsync();
    }

    private static void AssertDisabled(IRenderedComponent<Options> page, string button, bool expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, Button(Frame(page), button).HasAttribute("disabled")));

    private static void AssertRows(IRenderedComponent<Options> page, params string[] expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, Fields(page, MinNeed).Zip(Fields(page, Missing), (need, missing) => $"{need.GetAttribute("value")}:{missing.GetAttribute("value")}")));
}
