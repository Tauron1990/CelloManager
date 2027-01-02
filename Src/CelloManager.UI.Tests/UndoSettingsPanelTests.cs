// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The time within which a booking can be taken back, in the options.</summary>
public sealed class UndoSettingsPanelTests : EditorTestContext
{
    private const string Title = "Rücknahme von Buchungen";
    private const string SavedMessage = "Die Zeit für Rücknahmen wurde gespeichert.";

    [Fact]
    public void FrameStandsBetweenOrderLevelsAndOrderMail()
    {
        StockHistory.Current.OnNext(new UndoSettings(7));

        IRenderedComponent<Options> page = OpenPage();

        IElement[] frames = [.. Panel(page).Children];
        Assert.Equal(7, frames.Length);
        Assert.Contains("Bestellstufen", frames[0].TextContent, StringComparison.Ordinal);
        Assert.Contains(Title, frames[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("Bestell-E-Mail", frames[2].TextContent, StringComparison.Ordinal);
        Assert.Contains("Aufbewahrung von Rückmeldungen", frames[3].TextContent, StringComparison.Ordinal);
        Assert.Contains("Aufbewahrung von Aufträgen", frames[4].TextContent, StringComparison.Ordinal);
        Assert.Contains("Weiterverarbeitung", frames[5].TextContent, StringComparison.Ordinal);
        Assert.Contains("Verbrauch der Aufträge", frames[6].TextContent, StringComparison.Ordinal);
        Assert.Equal("7", Field(page).GetAttribute("value"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("60")]
    public async Task OnlySavingAppliesTheTime(string minutes)
    {
        IRenderedComponent<Options> page = OpenPage();
        await Field(page).InputAsync(minutes);
        Assert.Empty(StockHistory.Saved);

        await Save(page);

        Assert.Equal(new UndoSettings(int.Parse(minutes)), Assert.Single(StockHistory.Saved));
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
        await Field(page).InputAsync("3");
        page.WaitForAssertion(() => Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("-1", "Der Wert muss zwischen 0 und 60 liegen.")]
    [InlineData("61", "Der Wert muss zwischen 0 und 60 liegen.")]
    [InlineData("", "Bitte einen Wert eingeben.")]
    public async Task InvalidTimeIsExplainedAtTheFieldAndCannotBeSaved(string invalid, string message)
    {
        IRenderedComponent<Options> page = OpenPage();

        await Field(page).InputAsync(invalid);

        AssertSave(page, false);
        page.WaitForAssertion(() => Assert.Contains(message, Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Equal("true", Field(page).GetAttribute("aria-invalid"));
        await Field(page).InputAsync("5");
        AssertSave(page, true);
    }

    [Fact]
    public void NothingCanBeSavedBeforeTheServerHasAnswered()
    {
        StockHistory.IsConnected = false;

        IRenderedComponent<Options> page = OpenPage();

        AssertSave(page, false);
    }

    [Fact]
    public async Task ChangesFromOtherBrowsersAppearUnlessThereIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        StockHistory.Current.OnNext(new UndoSettings(9));
        AssertValue(page, "9");

        await Field(page).InputAsync("12");
        StockHistory.Current.OnNext(new UndoSettings(20));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        AssertValue(page, "12");

        await Save(page);
        Assert.Equal(new UndoSettings(12), Assert.Single(StockHistory.Saved));
        StockHistory.Current.OnNext(new UndoSettings(30));
        AssertValue(page, "30");
    }

    [Fact]
    public async Task FailedRequestAndRejectionKeepTheInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Field(page).InputAsync("12");
        StockHistory.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Save(page));

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertValue(page, "12");
        StockHistory.RequestError = null;
        StockHistory.Rejection = new ErrorMessage(Title, "Der Server lehnt das ab.");
        await Save(page);
        page.WaitForAssertion(() => Assert.Contains("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        AssertValue(page, "12");
        StockHistory.Rejection = null;
        await Save(page);
        Assert.Equal(new UndoSettings(12), Assert.Single(StockHistory.Saved));
    }

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "cellomanager"));

    private static IElement Panel(IRenderedComponent<Options> page)
        => page.Find($"[role=tabpanel][aria-labelledby='{page.FindAll("[role=tab]").Single(tab => tab.TextContent.Trim() == "Cello Manager").Id}']");

    private static IElement Frame(IRenderedComponent<Options> page)
        => Assert.Single(Panel(page).Children, frame => frame.TextContent.Contains(Title, StringComparison.Ordinal));

    private static IElement Field(IRenderedComponent<Options> page) => page.Find($"[id='{Assert.Single(Frame(page).QuerySelectorAll("label[for]")).GetAttribute("for")}']");

    private static async Task Save(IRenderedComponent<Options> page)
    {
        AssertSave(page, true);
        await Button(Frame(page), "Speichern").ClickAsync();
    }

    private static void AssertSave(IRenderedComponent<Options> page, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Frame(page), "Speichern").HasAttribute("disabled")));

    private static void AssertValue(IRenderedComponent<Options> page, string expected)
        => page.WaitForAssertion(() => Assert.Equal(expected, Field(page).GetAttribute("value")));
}
