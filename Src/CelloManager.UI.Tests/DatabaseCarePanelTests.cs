// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>The size of the databases and the button that compacts them, in the options.</summary>
public sealed class DatabaseCarePanelTests : EditorTestContext
{
    private const string Title = "Datenbankpflege";
    private const string CompactButton = "Jetzt verkleinern";
    private const string Running = "Die Datenbanken werden gerade verkleinert.";

    private static readonly DatabaseUsage Usage = new(4_200_000, 900_000);

    public DatabaseCarePanelTests() => Care.Change(status => status with { Usage = Usage });

    [Fact]
    public void FrameStandsBelowTheInformationAboutTheProgram()
    {
        IRenderedComponent<Options> page = Render<Options>();

        IElement[] frames = [.. page.Find("[role=tabpanel]").Children];
        Assert.Equal(2, frames.Length);
        Assert.Contains("Über CelloManager", frames[0].TextContent, StringComparison.Ordinal);
        Assert.Contains(Title, frames[1].TextContent, StringComparison.Ordinal);
        AssertText(page, "Der Server prüft jede Nacht, ob sich das Verkleinern der Datenbanken lohnt.", "Größe aller Datenbanken: 4,2 MB", "Davon leer: etwa 0,9 MB (21 %)");
        AssertNoText(page, "lohnt sich gerade nicht", "kleiner.", Running);
        AssertButton(page, true);
    }

    [Fact]
    public void WithoutEmptySpaceTheButtonCanStillBeUsed()
    {
        Care.Change(status => status with { Usage = new DatabaseUsage(4_200_000, 0) });

        IRenderedComponent<Options> page = Render<Options>();

        AssertText(page, "Davon leer: nichts", "lohnt sich gerade nicht");
        AssertButton(page, true);
    }

    [Fact]
    public void EveryOpeningMeasuresAgainAndLocksTheButtonUntilTheAnswer()
    {
        Render<Options>();
        Assert.Equal(1, Care.Measurements);
        TaskCompletionSource answer = new();
        Care.Measuring = answer.Task;

        IRenderedComponent<Options> page = Render<Options>();

        Assert.Equal(2, Care.Measurements);
        AssertText(page, "wird ermittelt");
        AssertButton(page, false);
        answer.SetResult();
        AssertButton(page, true);
        AssertNoText(page, "wird ermittelt");
    }

    [Fact]
    public void WithoutValuesTheButtonIsLocked()
    {
        Care.Change(_ => new DatabaseCareStatus(IsUnreadable: true));

        IRenderedComponent<Options> page = Render<Options>();

        AssertText(page, "lässt sich gerade nicht ermitteln");
        AssertNoText(page, "MB", "wird ermittelt");
        AssertButton(page, false);
        Care.Change(_ => new DatabaseCareStatus(Usage));
        AssertText(page, "4,2 MB");
        AssertNoText(page, "nicht ermitteln");
        AssertButton(page, true);
    }

    [Fact]
    public async Task UnreachableServerShowsNoOldValuesUntilItAnswersAgain()
    {
        Care.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<Options>? page = null;

        ErrorMessage error = await ReportedError(() =>
                                                 {
                                                     page = Render<Options>();
                                                     return Task.CompletedTask;
                                                 });

        Assert.Equal("Server nicht erreichbar", error.Message);
        AssertText(page!, "lässt sich gerade nicht ermitteln");
        AssertNoText(page!, "4,2 MB");
        AssertButton(page!, false);
        Care.Change(status => status with { Usage = new DatabaseUsage(5_000_000, 0) });
        AssertText(page!, "5,0 MB");
        AssertButton(page!, true);
    }

    // A new process of the server has not measured anything yet and sends the empty state after the reconnect.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RestartedServerIsAskedToMeasureAgain(bool wasUnreachable)
    {
        IRenderedComponent<Options>? page = null;
        if(wasUnreachable)
        {
            Care.RequestError = new HttpRequestException("Server nicht erreichbar");
            await ReportedError(() =>
                                {
                                    page = Render<Options>();
                                    return Task.CompletedTask;
                                });
            Care.RequestError = null;
        }
        else
        {
            page = Render<Options>();
        }

        TaskCompletionSource answer = new();
        Care.Measuring = answer.Task;
        Care.Change(_ => new DatabaseCareStatus());

        page!.WaitForAssertion(() => Assert.Equal(2, Care.Measurements));
        AssertText(page!, "wird ermittelt");
        AssertButton(page!, false);
        Care.Change(_ => new DatabaseCareStatus(Usage));
        answer.SetResult();
        AssertText(page!, "4,2 MB");
        AssertButton(page!, true);
        Assert.Equal(2, Care.Measurements);
    }

    [Fact]
    public async Task ClickStartsAtOnceAndEndsWithTheGain()
    {
        IRenderedComponent<Options> page = Render<Options>();

        await Click(page);
        Assert.True(Assert.Single(Care.Runs).IsInitialized());
        Care.Change(status => status with { IsCompacting = true });
        AssertText(page, Running);
        Assert.NotEmpty(Frame(page).QuerySelectorAll("[role=progressbar]"));
        AssertButton(page, false);

        Care.Change(status => status with { Usage = new DatabaseUsage(3_300_000, 0) });
        Care.Finish(900_000);

        AssertText(page, "Größe aller Datenbanken: 3,3 MB", "Die Datenbanken sind jetzt 0,9 MB kleiner.");
        AssertNoText(page, Running);
        AssertButton(page, true);

        // Whoever opens the options again does not read old news.
        IRenderedComponent<Options> later = Render<Options>();
        AssertText(later, "3,3 MB");
        AssertNoText(later, "kleiner.");
    }

    [Fact]
    public async Task WithoutAGainTheFrameSaysSo()
    {
        IRenderedComponent<Options> page = Render<Options>();

        await Click(page);
        Care.Finish(0);

        AssertText(page, "Die Datenbanken waren schon so klein wie möglich.");
    }

    [Fact]
    public async Task UnchangedDatabasesAreNamedWithTheirReason()
    {
        IRenderedComponent<Options> page = Render<Options>();

        await Click(page);
        Care.Finish(300_000, new CompactionFailure("spools.db", "Benötigt werden 8,4 MB."));
        AssertText(page, "Die Datenbanken sind jetzt 0,3 MB kleiner.", "spools.db wurde nicht verkleinert. Benötigt werden 8,4 MB.");

        await Click(page);
        Care.Finish(0, new CompactionFailure("spools.db", "Erster Grund."), new CompactionFailure("tasks.db", "Zweiter Grund."));
        AssertText(page, "spools.db wurde nicht verkleinert. Erster Grund.", "tasks.db wurde nicht verkleinert. Zweiter Grund.");
        AssertNoText(page, "so klein wie möglich", "MB kleiner.");
    }

    [Fact]
    public void OtherBrowsersShowTheProgressAndTheValuesButNoGain()
    {
        IRenderedComponent<Options> page = Render<Options>();

        Care.Change(status => status with { IsCompacting = true });
        AssertText(page, Running);
        AssertButton(page, false);
        Care.Change(_ => new DatabaseCareStatus(new DatabaseUsage(3_300_000, 0), LastCompaction: new CompactionResult(EntityId.CreateNew(), 900_000, [new CompactionFailure("tasks.db", "Grund.")])));

        AssertText(page, "3,3 MB");
        AssertNoText(page, Running, "kleiner.", "tasks.db");
        AssertButton(page, true);
    }

    [Fact]
    public async Task RejectionIsShownUntilTheOtherWorkHasEnded()
    {
        IRenderedComponent<Options> page = Render<Options>();
        Care.Rejection = new ErrorMessage(Title, "Die Datenbankpflege läuft bereits.");

        await Click(page);
        AssertText(page, "Die Datenbankpflege läuft bereits.");
        Care.Change(status => status with { IsCompacting = true });
        AssertText(page, "Die Datenbankpflege läuft bereits.", Running);
        Care.Change(status => status with { IsCompacting = false });
        AssertNoText(page, "läuft bereits", Running);
        Care.Rejection = null;

        await Click(page);
        Care.Finish(900_000);
        AssertText(page, "0,9 MB kleiner.");
    }

    [Fact]
    public async Task LostResponseIsReportedAndTheResultStillArrives()
    {
        IRenderedComponent<Options> page = Render<Options>();
        Care.RequestError = new HttpRequestException("Verbindung verloren");

        ErrorMessage error = await ReportedError(() => Click(page));
        Assert.Equal("Verbindung verloren", error.Message);
        Care.Finish(900_000);

        AssertText(page, "0,9 MB kleiner.");
    }

    [Fact]
    public async Task ResultOfARunningCompactionIsShownAfterReturningToTheOptions()
    {
        await Click(Render<Options>());
        Care.Change(status => status with { IsCompacting = true });

        IRenderedComponent<Options> page = Render<Options>();
        AssertText(page, Running);
        Care.Finish(900_000);

        AssertText(page, "0,9 MB kleiner.");
    }

    private static IElement Frame(IRenderedComponent<Options> page)
        => Assert.Single(page.Find("[role=tabpanel]").Children, frame => frame.TextContent.Contains(Title, StringComparison.Ordinal));

    private static async Task Click(IRenderedComponent<Options> page)
    {
        AssertButton(page, true);
        await Button(Frame(page), CompactButton).ClickAsync();
    }

    private static void AssertButton(IRenderedComponent<Options> page, bool isEnabled)
        => page.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Frame(page), CompactButton).HasAttribute("disabled")));

    private static void AssertText(IRenderedComponent<Options> page, params string[] expected)
        => page.WaitForAssertion(() => Assert.All(expected, text => Assert.Contains(text, Frame(page).TextContent, StringComparison.Ordinal)));

    private static void AssertNoText(IRenderedComponent<Options> page, params string[] unexpected)
        => page.WaitForAssertion(() => Assert.All(unexpected, text => Assert.DoesNotContain(text, Frame(page).TextContent, StringComparison.Ordinal)));
}
