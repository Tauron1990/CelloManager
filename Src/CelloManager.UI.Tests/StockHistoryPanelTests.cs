// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Xunit;
using static ColloManager.Services.Logic.Foil.StockHistory.StockMovementKind;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The tab "Verlauf" of the foil editor.</summary>
public sealed class StockHistoryPanelTests : EditorTestContext
{
    private const string Older = "Ältere anzeigen";
    private const string Empty = "Keine Bewegungen vorhanden";

    private static readonly SpoolData Matt50 = Foil("50", "Matt", 4);
    private static readonly SpoolData Gloss50 = Foil("50", "Glanz", 2);

    [Fact]
    public void HistoryIsTheFourthTab()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();

        Assert.Equal(["Folien", "Preise", "Import / Export", "Verlauf"], page.FindAll("[role=tab]").Where(tab => tab.Closest("[role=tabpanel]") is null).Select(tab => tab.TextContent.Trim()));
        page.WaitForAssertion(() => Assert.Contains(Empty, Panel(page, "Verlauf").TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain(Older, Panel(page, "Verlauf").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NewestMovementStandsFirstWithTheTimeOfTheBrowser()
    {
        StockHistory.Record(Gloss50, Delivery, 3, new DateTimeOffset(2026, 12, 30, 8, 5, 0, TimeSpan.Zero));
        StockHistory.Record(Matt50, Withdrawal, -1, new DateTimeOffset(2026, 12, 31, 12, 30, 0, TimeSpan.Zero));

        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();

        AssertRows(page, "01.01.2027 01:30|Matt 50|Entnahme|\u22121|4", "30.12.2026 21:05|Glanz 50|Lieferung|+3|2");
    }

    [Theory]
    [InlineData(Withdrawal, "Entnahme")]
    [InlineData(Receipt, "Zugang")]
    [InlineData(ReversedWithdrawal, "Rücknahme")]
    [InlineData(ReversedReceipt, "Rücknahme")]
    [InlineData(Return, "Rückgabe")]
    [InlineData(Delivery, "Lieferung")]
    [InlineData(StockMovementKind.Correction, "Korrektur")]
    [InlineData(Import, "Import")]
    [InlineData(InitialStock, "Anfangsbestand")]
    [InlineData(Deletion, "Löschung")]
    public void EveryKindHasItsName(StockMovementKind kind, string expected)
    {
        StockHistory.Record(Matt50, kind, 0);

        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();

        page.WaitForAssertion(() => Assert.Equal($"Matt 50|{expected}|0|4", Assert.Single(Rows(page)).Split('|', 2)[1]));
    }

    [Fact]
    public async Task OlderMovementsAreAddedPageByPage()
    {
        RecordMany(Matt50, 120);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 50);

        await ShowOlder(page);
        AssertCount(page, 100);
        await ShowOlder(page);

        AssertCount(page, 120);
        page.WaitForAssertion(() => Assert.DoesNotContain(Older, Panel(page, "Verlauf").TextContent, StringComparison.Ordinal));
        Assert.Equal(Enumerable.Range(1, 120).Reverse().Select(number => $"+{number}"), Rows(page).Select(row => row.Split('|')[3]));
    }

    [Fact]
    public async Task NewMovementsAppearAndKeepFilterAndLoadedRows()
    {
        RecordMany(Matt50, 60);
        StockHistory.Record(Gloss50, Delivery, 1);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        await Choose(page, "Folie", "Matt 50");
        AssertCount(page, 50);
        await ShowOlder(page);
        AssertCount(page, 60);

        StockHistory.Record(Gloss50, Withdrawal, -1);
        StockHistory.Record(Matt50, Withdrawal, -7);

        AssertCount(page, 61);
        Assert.Equal("\u22127", Rows(page)[0].Split('|')[3]);
        Assert.All(Rows(page), row => Assert.Contains("Matt 50", row, StringComparison.Ordinal));
        Assert.Equal(61, Rows(page).Distinct().Count());
    }

    [Fact]
    public async Task MovementDuringLoadingIsNeitherLostNorDoubled()
    {
        RecordMany(Matt50, 120);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 50);
        StockHistory.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task loading = ShowOlder(page);

        StockHistory.Record(Matt50, Withdrawal, -1);
        StockHistory.Record(Matt50, Withdrawal, -2);
        StockHistory.Gate.SetResult();
        await loading.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        AssertCount(page, 102);
        Assert.Equal(["\u22122", "\u22121", "+120"], Rows(page).Take(3).Select(row => row.Split('|')[3]));
        Assert.Equal(102, Rows(page).Distinct().Count());
    }

    [Fact]
    public async Task BothFiltersAskForTheWholeHistory()
    {
        StockHistory.Record(Gloss50, Withdrawal, -1);
        StockHistory.Record(Gloss50, Delivery, 2);
        RecordMany(Matt50, 60);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 50);

        await Choose(page, "Folie", "Glanz 50");
        AssertCount(page, 2);
        await Choose(page, "Anzeigen", "Verbrauch");
        AssertCount(page, 1);
        Assert.Equal(new StockMovementQuery(Gloss50.Id, StockMovementGroup.Consumption), StockHistory.Queries[^1]);

        await Choose(page, "Anzeigen", "Korrekturen");
        page.WaitForAssertion(() => Assert.Contains(Empty, Panel(page, "Verlauf").TextContent, StringComparison.Ordinal));
        await Choose(page, "Anzeigen", "Alle Bewegungen");
        AssertCount(page, 2);
        await Choose(page, "Folie", "Alle");
        AssertCount(page, 50);
    }

    [Fact]
    public async Task FilterOffersTheGroupsAndAllFoilsWithDeletedOnesMarked()
    {
        StockHistory.Record(Matt50, Deletion, -1);
        StockHistory.Record(Gloss50, InitialStock, 1);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 2);

        Assert.Equal(["Alle", "Glanz 50", "Matt 50 (gelöscht)"], await Open(page, "Folie"));
        await Box(page, "Folie").KeyDownAsync("Escape");
        Assert.Equal(["Alle Bewegungen", "Verbrauch", "Zugänge", "Korrekturen"], await Open(page, "Anzeigen"));
    }

    [Fact]
    public async Task RenamedFoilChangesTheShownRows()
    {
        StockHistory.Record(Matt50, Withdrawal, -1);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 1);

        StockHistory.Rename(Matt50, Foil("55", "Matt"));

        page.WaitForAssertion(() => Assert.Contains("Matt 55", Assert.Single(Rows(page)), StringComparison.Ordinal));
    }

    [Fact]
    public async Task FilterSurvivesAReconnect()
    {
        StockHistory.Record(Gloss50, Withdrawal, -1);
        StockHistory.Record(Matt50, Withdrawal, -2);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        await Choose(page, "Folie", "Glanz 50");
        AssertCount(page, 1);
        StockHistoryFoil[] foils = [.. StockHistory.History.Items];

        StockHistory.History.Clear();
        StockHistory.History.Edit(update => update.Load(foils));
        StockHistory.Record(Gloss50, Withdrawal, -3);

        AssertCount(page, 2);
        Assert.All(Rows(page), row => Assert.Contains("Glanz 50", row, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LateAnswerOfAnotherFilterIsIgnored()
    {
        StockHistory.Record(Gloss50, Withdrawal, -1);
        StockHistory.Record(Matt50, Withdrawal, -2);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 2);
        StockHistory.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Choose(page, "Folie", "Glanz 50");
        await Choose(page, "Folie", "Matt 50");

        StockHistory.Gate.SetResult();

        page.WaitForAssertion(() => Assert.Contains("Matt 50", Assert.Single(Rows(page)), StringComparison.Ordinal));
    }

    [Fact]
    public async Task FailedRequestIsReportedAndCanBeRepeated()
    {
        RecordMany(Matt50, 60);
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        AssertCount(page, 50);
        StockHistory.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => ShowOlder(page));

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertCount(page, 50);
        StockHistory.RequestError = null;
        await ShowOlder(page);
        AssertCount(page, 60);
    }

    [Fact]
    public async Task ClosedPageNoLongerLoadsMovements()
    {
        StockHistory.Record(Matt50, Withdrawal, -1);
        AssertCount(Render<FoilEditor>(), 1);
        await DisposeComponentsAsync();
        int queries = StockHistory.Queries.Count;

        StockHistory.Record(Matt50, Withdrawal, -1);
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Equal(queries, StockHistory.Queries.Count);
        AssertCount(Render<FoilEditor>(), 2);
    }

    private void RecordMany(SpoolData foil, int count)
    {
        for (var number = 1; number <= count; number++)
        {
            StockHistory.Record(foil, Receipt, number);
        }
    }

    private static string[] Rows(IRenderedComponent<FoilEditor> page)
        =>
        [
            .. Panel(page, "Verlauf").QuerySelectorAll("tbody tr")
                                     .Where(row => row.QuerySelectorAll("td").Length == 5)
                                     .Select(row => string.Join('|', row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()))),
        ];

    private static void AssertRows(IRenderedComponent<FoilEditor> page, params string[] expected) => page.WaitForAssertion(() => Assert.Equal(expected, Rows(page)));

    private static void AssertCount(IRenderedComponent<FoilEditor> page, int expected) => page.WaitForAssertion(() => Assert.Equal(expected, Rows(page).Length));

    private static async Task ShowOlder(IRenderedComponent<FoilEditor> page)
    {
        page.WaitForAssertion(() => Assert.False(Button(page, "Verlauf", Older).HasAttribute("disabled")));
        await Button(page, "Verlauf", Older).ClickAsync();
    }

    private static IElement Box(IRenderedComponent<FoilEditor> page, string label)
        => page.FindAll("[role=combobox]")
               .Single(box => page.Find($"[id='{box.GetAttribute("aria-labelledby")?.Split(' ')[0]}']").TextContent.Trim() == label);

    private static async Task<string[]> Open(IRenderedComponent<FoilEditor> page, string label)
    {
        await Box(page, label).ClickAsync();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role=option]")));
        return [.. page.FindAll("[role=option]").Select(option => option.TextContent.Trim())];
    }

    private static async Task Choose(IRenderedComponent<FoilEditor> page, string label, string option)
    {
        await Open(page, label);
        await page.FindAll("[role=option]").Single(candidate => candidate.TextContent.Trim() == option).ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("[role=option]")));
    }
}
