// ReSharper disable All

using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The surcharge for waste in the options.</summary>
public sealed class JobConsumptionPanelTests : FeedbackTestContext
{
    private const string Title = "Verbrauch der Aufträge";
    private const string Label = "Zuschlag für Verschnitt";
    private const string SavedMessage = "Der Zuschlag wurde gespeichert.";
    private const string OutOfRange = "Der Wert muss zwischen 0 und 100 liegen.";

    [Fact]
    public async Task FrameStandsBelowTheFinishingAndExplainsTheSurcharge()
    {
        IRenderedComponent<Options> page = OpenPage();

        List<IElement> frames = [.. Frame(page).ParentElement!.Children];
        Assert.Contains("Weiterverarbeitung", frames[frames.IndexOf(Frame(page)) - 1].TextContent, StringComparison.Ordinal);
        Assert.Contains(
            "Dieser Zuschlag wird auf den berechneten Verbrauch aller Aufträge aufgeschlagen, zum Beispiel für Einrichten und Ausschuss.",
            string.Join(' ', Frame(page).TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
            StringComparison.Ordinal);
        Assert.Contains("%", Frame(page).TextContent, StringComparison.Ordinal);
        page.WaitForAssertion(() => Assert.Equal("0", Input(page).GetAttribute("value")));
        await SelectOnFocusAssert.BrowserSelects(JSInterop, Frame(page).QuerySelectorAll("input[type=number]"), 1);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("2.5")]
    [InlineData("100")]
    public async Task OnlySavingAppliesTheSurcharge(string waste)
    {
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(7));
        IRenderedComponent<Options> page = OpenPage();
        await Enter(page, waste);
        Assert.Empty(Jobs.SavedConsumption);

        await Save(page);

        Assert.Equal(new ConsumptionSettings(decimal.Parse(waste, CultureInfo.InvariantCulture)), Assert.Single(Jobs.SavedConsumption));
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
        await Enter(page, "9");
        page.WaitForAssertion(() => Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("-1", OutOfRange)]
    [InlineData("100.1", OutOfRange)]
    [InlineData("2.55", "Es ist höchstens eine Nachkommastelle erlaubt.")]
    [InlineData("", "Bitte einen Wert eingeben.")]
    public async Task InvalidInputIsExplainedAtTheFieldAndCannotBeSaved(string invalid, string message)
    {
        IRenderedComponent<Options> page = OpenPage();

        await Enter(page, invalid);

        AssertSave(page, false);
        page.WaitForAssertion(() => Assert.Contains(message, Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Equal("true", Input(page).GetAttribute("aria-invalid"));

        await Enter(page, "3");
        AssertSave(page, true);
        page.WaitForAssertion(() => Assert.DoesNotContain(message, Frame(page).TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void NothingCanBeChangedBeforeTheServerHasAnswered()
    {
        Jobs.SendsConsumption = false;

        IRenderedComponent<Options> page = OpenPage();

        Assert.True(Input(page).HasAttribute("disabled"));
        AssertSave(page, false);
        Assert.DoesNotContain("Bitte einen Wert eingeben.", Frame(page).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChangesFromOtherBrowsersAppearUnlessThereIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(9));
        page.WaitForAssertion(() => Assert.Equal("9", Input(page).GetAttribute("value")));

        await Enter(page, "12");
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(20));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal("12", Input(page).GetAttribute("value"));

        await Save(page);
        Assert.Equal(new ConsumptionSettings(12), Assert.Single(Jobs.SavedConsumption));
        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(20));
        page.WaitForAssertion(() => Assert.Equal("20", Input(page).GetAttribute("value")));
    }

    [Fact]
    public async Task ClearedFieldIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Enter(page, "");

        Jobs.CurrentConsumption.OnNext(new ConsumptionSettings(20));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.NotEqual("20", Input(page).GetAttribute("value"));
        AssertSave(page, false);
    }

    [Fact]
    public async Task RejectionIsShownAndKeepsTheInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Enter(page, "12");
        Jobs.ConsumptionRejection = new ErrorMessage(Title, "Der Server lehnt das ab.");

        await Save(page);

        page.WaitForAssertion(() => Assert.Contains("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain(SavedMessage, Frame(page).TextContent, StringComparison.Ordinal);
        Assert.Equal("12", Input(page).GetAttribute("value"));

        Jobs.ConsumptionRejection = null;
        await Save(page);
        page.WaitForAssertion(() => Assert.DoesNotContain("Der Server lehnt das ab.", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Single(Jobs.SavedConsumption);
    }

    [Fact]
    public async Task FailedRequestIsReportedAndKeepsTheInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Enter(page, "12");
        AssertSave(page, true);
        Jobs.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Save(page));

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal("12", Input(page).GetAttribute("value"));
        Assert.Empty(Jobs.SavedConsumption);
        Jobs.RequestError = null;
        await Save(page);
        Assert.Single(Jobs.SavedConsumption);
    }

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "cellomanager"));

    private static IElement Frame(IRenderedComponent<Options> page)
        => Assert.Single(page.FindAll("[role=tabpanel] > .flare-paper"), frame => frame.TextContent.Contains(Title, StringComparison.Ordinal));

    private static IElement Input(IRenderedComponent<Options> page) => Field(page, Frame(page), Label);

    private static async Task Enter(IRenderedComponent<Options> page, string waste)
    {
        page.WaitForAssertion(() => Assert.False(Input(page).HasAttribute("disabled")));
        await Input(page).InputAsync(waste);
    }

    private static async Task Save(IRenderedComponent<Options> page)
    {
        AssertSave(page, true);
        await Button(Frame(page), "Speichern").ClickAsync();
    }

    private static void AssertSave(IRenderedComponent<Options> page, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Frame(page), "Speichern").HasAttribute("disabled")));
}
