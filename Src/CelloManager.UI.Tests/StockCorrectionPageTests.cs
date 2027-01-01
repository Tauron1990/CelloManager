// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The page that books counted amounts.</summary>
public sealed class StockCorrectionPageTests : EditorTestContext
{
    private const string Book = "Korrekturen buchen";
    private const string Back = "Zurück zu den Folien";
    private const string OutOfRange = "Der Wert muss zwischen 0 und 32766 liegen.";

    private static readonly SpoolData Matt100 = Foil("100", "Matt", 2);
    private static readonly SpoolData Matt70 = Foil("70", "Matt", 4);
    private static readonly SpoolData Matt50 = Foil("50", "Matt", 8);
    private static readonly SpoolData Gloss60 = Foil("60", "Glanz", 1);

    [Fact]
    public void FoilsAreSortedLikeInTheViewerAndNothingIsCountedYet()
    {
        AddFoils(Matt50, Matt100, Gloss60, Matt70);

        IRenderedComponent<Correction> page = Render<Correction>();

        page.WaitForAssertion(() => Assert.Equal(["Glanz", "Matt"], page.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim())));
        Select(page, "Matt");
        page.WaitForAssertion(() => Assert.Equal(
                                  ["Gezählte Menge von Matt 100", "Gezählte Menge von Matt 70", "Gezählte Menge von Matt 50"],
                                  page.FindAll("input[aria-label]").Select(field => field.GetAttribute("aria-label"))));
        Assert.All(page.FindAll("input[aria-label]"), field => Assert.True(string.IsNullOrEmpty(field.GetAttribute("value"))));
        AssertSummary(page, "0 gezählt, 0 Abweichungen");
        AssertBook(page, false);
    }

    [Fact]
    public async Task BrowserSelectsTheCountOnFocus()
    {
        AddFoils(Matt50, Matt70);

        IRenderedComponent<Correction> page = Render<Correction>();

        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("input[type=number]")));
        await SelectOnFocusAssert.BrowserSelects(JSInterop, page.FindAll("input[type=number]"), 2);
    }

    [Fact]
    public async Task AllDifferencesOfAllCategoriesAreBookedTogether()
    {
        IRenderedComponent<Correction> page = Open(Matt50, Matt100, Gloss60, Matt70);
        await Count(page, Gloss60, "3");
        Select(page, "Matt");
        await Count(page, Matt100, "1");
        await Count(page, Matt70, "4");
        AssertRow(page, Matt100, "\u22121");
        AssertRow(page, Matt70, "stimmt");
        AssertSummary(page, "3 gezählt, 2 Abweichungen");
        Select(page, "Glanz");
        AssertRow(page, Gloss60, "+2");
        Assert.Equal("3", Field(page, Gloss60).GetAttribute("value"));

        await Button(page, Book).ClickAsync();

        Assert.Equal(
            [new StockCorrection(Gloss60.Id, 3, 1), new StockCorrection(Matt100.Id, 1, 2)],
            Assert.Single(Spools.Corrected).OrderByDescending(correction => correction.Counted.Value));
        page.WaitForAssertion(() => Assert.Contains("2 Korrekturen wurden gebucht.", page.Markup, StringComparison.Ordinal));
        AssertSummary(page, "0 gezählt, 0 Abweichungen");
        AssertBook(page, false);
        Assert.True(string.IsNullOrEmpty(Field(page, Gloss60).GetAttribute("value")));
        Assert.Empty(page.FindAll("[role=dialog]"));
    }

    [Fact]
    public async Task CountWithoutADifferenceCannotBeBooked()
    {
        IRenderedComponent<Correction> page = Open(Matt70);
        await Count(page, Matt70, "4");
        AssertSummary(page, "1 gezählt, 0 Abweichungen");
        AssertBook(page, false);

        await Count(page, Matt70, "5");
        AssertSummary(page, "1 gezählt, 1 Abweichung");
        AssertBook(page, true);

        await Count(page, Matt70, "");
        AssertSummary(page, "0 gezählt, 0 Abweichungen");
        AssertBook(page, false);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("32767")]
    public async Task InvalidAmountIsExplainedAtTheFieldAndLocksTheBooking(string invalid)
    {
        IRenderedComponent<Correction> page = Open(Matt50, Gloss60);
        await Count(page, Gloss60, "3");
        Select(page, "Matt");

        await Count(page, Matt50, invalid);

        page.WaitForAssertion(() => Assert.Contains(OutOfRange, page.Markup, StringComparison.Ordinal));
        Assert.Equal("true", Field(page, Matt50).GetAttribute("aria-invalid"));
        AssertBook(page, false);

        await Count(page, Matt50, "32766");
        page.WaitForAssertion(() => Assert.DoesNotContain(OutOfRange, page.Markup, StringComparison.Ordinal));
        AssertBook(page, true);
    }

    [Fact]
    public async Task LaterBookingsKeepTheDifferenceAndShowTheResult()
    {
        IRenderedComponent<Correction> page = Open(Matt50, Matt70);
        await Count(page, Matt50, "5");
        await Count(page, Matt70, "4");

        AddFoils(Matt50 with { Amount = 7 }, Matt70 with { Amount = 9 });

        AssertRow(page, Matt50, "\u22123, danach 4");
        AssertRow(page, Matt70, "stimmt, danach 9");
        await Button(page, Book).ClickAsync();
        Assert.Equal([new StockCorrection(Matt50.Id, 5, 8)], Assert.Single(Spools.Corrected));
        page.WaitForAssertion(() => Assert.Contains("1 Korrektur wurde gebucht.", page.Markup, StringComparison.Ordinal));
        Assert.Equal(4, Spools.Spools.Lookup(Matt50.Id).Value.Amount.Value);
    }

    [Fact]
    public async Task NewInputRefersToTheStockShownThen()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "5");
        AddFoils(Matt50 with { Amount = 7 });
        AssertRow(page, Matt50, "\u22123, danach 4");

        await Count(page, Matt50, "6");

        AssertRow(page, Matt50, "\u22121");
        await Button(page, Book).ClickAsync();
        Assert.Equal([new StockCorrection(Matt50.Id, 6, 7)], Assert.Single(Spools.Corrected));
    }

    [Fact]
    public async Task ShownResultRespectsTheLimits()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "1");

        AddFoils(Matt50 with { Amount = 3 });

        AssertRow(page, Matt50, "\u22127, danach 0");
    }

    [Fact]
    public async Task DeletedOrRenamedFoilDisappearsWithItsInput()
    {
        IRenderedComponent<Correction> page = Open(Matt50, Matt70);
        await Count(page, Matt50, "5");
        await Count(page, Matt70, "5");

        Spools.Spools.Edit(update =>
                           {
                               update.RemoveKey(Matt50.Id);
                               update.AddOrUpdate(Foil("55", "Matt", 8));
                           });

        AssertSummary(page, "1 gezählt, 1 Abweichung");
        Assert.Empty(page.FindAll("input[aria-label$=' 50']"));
        Assert.True(string.IsNullOrEmpty(Field(page, Foil("55", "Matt")).GetAttribute("value")));
        Assert.Equal("5", Field(page, Matt70).GetAttribute("value"));
    }

    [Fact]
    public async Task FoilDeletedWhileBookingIsExplainedAndKeepsTheInput()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "5");
        Spools.RejectRequests = true;

        await Button(page, Book).ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("Es wurde nichts gebucht", page.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("wurde gebucht.", page.Markup, StringComparison.Ordinal);
        Assert.Equal("5", Field(page, Matt50).GetAttribute("value"));
        AssertBook(page, true);
    }

    [Fact]
    public async Task UnreachableServerIsReportedAndKeepsTheInput()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "5");
        Spools.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Button(page, Book).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal("5", Field(page, Matt50).GetAttribute("value"));
        // The restored connection sends all foils again.
        Spools.Spools.Clear();
        Spools.RequestError = null;
        AddFoils(Matt50);
        page.WaitForAssertion(() => Assert.Equal("5", Field(page, Matt50).GetAttribute("value")));
        AssertBook(page, true);
        await Button(page, Book).ClickAsync();
        Assert.Single(Spools.Corrected);
    }

    [Fact]
    public async Task InputIsLockedDuringTheBooking()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "5");
        Spools.CorrectionGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        AssertBook(page, true);

        Task booking = Button(page, Book).ClickAsync();

        page.WaitForAssertion(() => Assert.True(Field(page, Matt50).HasAttribute("disabled")));
        AssertBook(page, false);
        Spools.CorrectionGate.SetResult();
        await booking.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        page.WaitForAssertion(() => Assert.False(Field(page, Matt50).HasAttribute("disabled")));
    }

    [Fact]
    public async Task BackAsksOnlyWhileThereIsInput()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "8");

        await Button(page, Back).ClickAsync();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[role=dialog]")));
        Assert.EndsWith("/", Address, StringComparison.Ordinal);
        await Button(page, "Abbrechen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[role=dialog]")));
        Assert.Equal("8", Field(page, Matt50).GetAttribute("value"));

        await Button(page, Back).ClickAsync();
        await Button(page, "Verwerfen").ClickAsync();
        Assert.EndsWith("/cellomanager", Address, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BackLeavesAtOnceWithoutInput()
    {
        IRenderedComponent<Correction> page = Open(Matt50);

        await Button(page, Back).ClickAsync();

        Assert.EndsWith("/cellomanager", Address, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("[role=dialog]"));
    }

    [Fact]
    public async Task InputIsLostWhenThePageIsLeft()
    {
        IRenderedComponent<Correction> page = Open(Matt50);
        await Count(page, Matt50, "5");

        await DisposeComponentsAsync();
        page = Open(Matt50);

        Assert.True(string.IsNullOrEmpty(Field(page, Matt50).GetAttribute("value")));
        AssertSummary(page, "0 gezählt, 0 Abweichungen");
    }

    [Fact]
    public async Task WithoutFoilsAHintAndTheWayBackRemain()
    {
        IRenderedComponent<Correction> page = Render<Correction>();

        Assert.Contains("Keine Folien vorhanden", page.Markup, StringComparison.Ordinal);
        await Button(page, Back).ClickAsync();
        Assert.EndsWith("/cellomanager", Address, StringComparison.Ordinal);
    }

    private string Address => Services.GetRequiredService<BunitNavigationManager>().Uri;

    private IRenderedComponent<Correction> Open(params SpoolData[] foils)
    {
        AddFoils(foils);
        IRenderedComponent<Correction> page = Render<Correction>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("input[aria-label]")));
        return page;
    }

    private static void Select(IRenderedComponent<Correction> page, string category)
    {
        page.FindAll("[role=tab]").Single(tab => tab.TextContent.Trim() == category).Click();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll($"input[aria-label^='Gezählte Menge von {category} ']")));
    }

    private static IElement Button(IRenderedComponent<Correction> page, string text) => Assert.Single(page.FindAll("button"), button => button.TextContent.Trim() == text);

    private static IElement Field(IRenderedComponent<Correction> page, SpoolData foil) => page.Find($"input[aria-label='Gezählte Menge von {foil.Category.Value} {foil.Name.Value}']");

    private static Task Count(IRenderedComponent<Correction> page, SpoolData foil, string value) => Field(page, foil).InputAsync(value);

    /// <summary>Compares the text that stands beside the input.</summary>
    private static void AssertRow(IRenderedComponent<Correction> page, SpoolData foil, string expected)
        => page.WaitForAssertion(() =>
                                 {
                                     IElement? row = Field(page, foil).ParentElement;
                                     while (row is not null && row.QuerySelector("[role=status]") is null)
                                     {
                                         row = row.ParentElement;
                                     }

                                     Assert.Equal(expected, row?.QuerySelector("[role=status]")?.TextContent.Trim());
                                 });

    private static void AssertSummary(IRenderedComponent<Correction> page, string expected)
        => page.WaitForAssertion(() => Assert.Contains(expected, page.Markup, StringComparison.Ordinal));

    private static void AssertBook(IRenderedComponent<Correction> page, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(page, Book).HasAttribute("disabled")));
}
