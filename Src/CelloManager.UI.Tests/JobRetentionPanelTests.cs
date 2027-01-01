// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>How long completed jobs are kept, in the options.</summary>
public sealed class JobRetentionPanelTests : FeedbackTestContext
{
    private const string Title = "Aufbewahrung von Aufträgen";
    private const string Question = "Frist verkürzen?";
    private const string SavedMessage = "Die Frist wurde gespeichert.";

    [Fact]
    public void FrameStandsBelowTheOneForFeedback()
    {
        IRenderedComponent<Options> page = OpenPage();

        List<IElement> frames = [.. Frame(page).ParentElement!.Children];

        Assert.Contains("Aufbewahrung von Rückmeldungen", frames[frames.IndexOf(Frame(page)) - 1].TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("120")]
    public async Task TimeIsSavedWithoutAQuestionIfNothingExpires(string months)
    {
        IRenderedComponent<Options> page = OpenPage();
        page.WaitForAssertion(() => Assert.Equal("24", Input(page).GetAttribute("value")));

        await Enter(page, months);
        await Save(page);

        Assert.Equal(new JobRetention(int.Parse(months)), Assert.Single(Jobs.Saved));
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Null(FindDialog(page, Question));
    }

    [Theory]
    [InlineData(1, "ist 1 abgeschlossener Auftrag abgelaufen")]
    [InlineData(3, "sind 3 abgeschlossene Aufträge abgelaufen")]
    public async Task ShorterTimeNamesTheNumberAndAsks(int count, string expected)
    {
        Jobs.Expiring = count;
        IRenderedComponent<Options> page = OpenPage();
        await Enter(page, "6");
        await Save(page);

        Assert.Contains(expected, Dialog(page, Question).TextContent, StringComparison.Ordinal);
        Assert.Empty(Jobs.Saved);
        await Button(Dialog(page, Question), "Abbrechen").ClickAsync();
        AssertClosed(page, Question);
        Assert.Empty(Jobs.Saved);
        Assert.Equal("6", Input(page).GetAttribute("value"));

        await Save(page);
        await Button(Dialog(page, Question), "Frist speichern").ClickAsync();
        Assert.Equal(new JobRetention(6), Assert.Single(Jobs.Saved));
        AssertClosed(page, Question);
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("0", "Der Wert muss zwischen 1 und 120 liegen.")]
    [InlineData("121", "Der Wert muss zwischen 1 und 120 liegen.")]
    [InlineData("", "Bitte einen Wert eingeben.")]
    public async Task InvalidTimeIsExplainedAtTheFieldAndCannotBeSaved(string invalid, string message)
    {
        IRenderedComponent<Options> page = OpenPage();

        await Enter(page, invalid);

        AssertSave(page, false);
        page.WaitForAssertion(() => Assert.Contains(message, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ChangesFromOtherBrowsersAppearUnlessThereIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        Jobs.Current.OnNext(new JobRetention(9));
        page.WaitForAssertion(() => Assert.Equal("9", Input(page).GetAttribute("value")));

        await Enter(page, "12");
        Jobs.Current.OnNext(new JobRetention(20));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Equal("12", Input(page).GetAttribute("value"));
    }

    [Fact]
    public async Task FailedRequestKeepsTheInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Enter(page, "12");
        AssertSave(page, true);
        Jobs.RequestError = new HttpRequestException("Server nicht erreichbar");
        ErrorMessage error = await ReportedError(() => Save(page));
        Assert.Equal("Server nicht erreichbar", error.Message);

        Assert.Equal("12", Input(page).GetAttribute("value"));
        Assert.Empty(Jobs.Saved);
    }

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "cellomanager"));

    private static IElement Frame(IRenderedComponent<Options> page)
        => Assert.Single(page.FindAll("[role=tabpanel] > .flare-paper"), frame => frame.TextContent.Contains(Title, StringComparison.Ordinal));

    private static IElement Input(IRenderedComponent<Options> page) => page.Find($"[id='{Assert.Single(Frame(page).QuerySelectorAll("label[for]")).GetAttribute("for")}']");

    private static async Task Enter(IRenderedComponent<Options> page, string months)
    {
        page.WaitForAssertion(() => Assert.False(Input(page).HasAttribute("disabled")));
        await Input(page).InputAsync(months);
    }

    private static async Task Save(IRenderedComponent<Options> page)
    {
        AssertSave(page, true);
        await Button(Frame(page), "Speichern").ClickAsync();
    }

    private static void AssertSave(IRenderedComponent<Options> page, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Frame(page), "Speichern").HasAttribute("disabled")));
}
