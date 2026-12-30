// ReSharper disable All

using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MessagesTests : EditorTestContext
{
    [Fact]
    public void WithoutMessagesAHintIsShown()
    {
        IRenderedComponent<Options> page = OpenPage();

        Assert.Contains("Keine Meldungen vorhanden", page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("tbody tr"));
    }

    [Fact]
    public void MessagesOfTheBrowserAreCollectedBeforeThePageIsOpened()
    {
        Render<MainLayout>();
        Dispatcher.Send(new InvalidOperationException("Lager nicht erreichbar"));

        IRenderedComponent<Options> page = OpenPage();

        page.WaitForAssertion(() =>
                              {
                                  string row = Assert.Single(Rows(page));
                                  Assert.Contains("Fehler", row, StringComparison.Ordinal);
                                  Assert.Contains("Browser", row, StringComparison.Ordinal);
                                  Assert.Contains(nameof(InvalidOperationException), row, StringComparison.Ordinal);
                                  Assert.Contains("Lager nicht erreichbar", row, StringComparison.Ordinal);
                              });
    }

    [Fact]
    public void ServerEntriesShowAllValuesWithTheNewestFirst()
    {
        DateTimeOffset time = new(2026, 12, 30, 10, 15, 20, TimeSpan.Zero);
        IRenderedComponent<Options> page = OpenPage();

        ServerLog.Log.AddOrUpdate([Entry("alt", time), Entry("neu", time.AddSeconds(5), LogSeverity.Warning), Entry("mittel", time.AddSeconds(2))]);

        page.WaitForAssertion(() => Assert.Equal(3, Rows(page).Count));
        IReadOnlyList<string> rows = Rows(page);
        Assert.Contains("neu", rows[0], StringComparison.Ordinal);
        Assert.Contains("mittel", rows[1], StringComparison.Ordinal);
        Assert.Contains("alt", rows[2], StringComparison.Ordinal);
        Assert.Contains("Warnung", rows[0], StringComparison.Ordinal);
        Assert.Contains("Fehler", rows[2], StringComparison.Ordinal);
        Assert.Contains("Server", rows[2], StringComparison.Ordinal);
        Assert.Contains("Import", rows[2], StringComparison.Ordinal);
        Assert.Contains(time.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture), rows[2], StringComparison.Ordinal);
    }

    [Fact]
    public void BothOriginsShareOneList()
    {
        Render<MainLayout>();
        IRenderedComponent<Options> page = OpenPage();
        ServerLog.Log.AddOrUpdate([Entry("früher", DateTimeOffset.UtcNow.AddHours(-1)), Entry("später", DateTimeOffset.UtcNow.AddHours(1))]);
        Dispatcher.Send(new ErrorMessage("Test", "jetzt"));

        page.WaitForAssertion(() => Assert.Equal(3, Rows(page).Count));

        Assert.Contains("später", Rows(page)[0], StringComparison.Ordinal);
        Assert.Contains("jetzt", Rows(page)[1], StringComparison.Ordinal);
        Assert.Contains("früher", Rows(page)[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnlyTheLatestHundredMessagesOfTheBrowserAreKept()
    {
        Render<MainLayout>();
        for (int number = 1; number <= 105; number++)
        {
            Dispatcher.Send(new ErrorMessage("Test", $"Nummer {number:000}"));
        }

        IRenderedComponent<Options> page = OpenPage();

        await WaitUntil(() => Rows(page) is { Count: 100 } rows && rows.Any(row => row.Contains("Nummer 105", StringComparison.Ordinal)));
        Assert.DoesNotContain(Rows(page), row => row.Contains("Nummer 005", StringComparison.Ordinal));
        Assert.Contains(Rows(page), row => row.Contains("Nummer 006", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(LogSeverity.Warning, "Warnung Verbindung: unterbrochen")]
    [InlineData(LogSeverity.Error, "Fehler Verbindung: unterbrochen")]
    public void SnackbarNamesTheSeverity(LogSeverity severity, string expected)
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Dispatcher.Send(new ErrorMessage("Verbindung", "unterbrochen", severity));

        layout.WaitForAssertion(() => Assert.Contains(expected, layout.Markup, StringComparison.Ordinal));
    }

    private static LogEntry Entry(string message, DateTimeOffset time, LogSeverity severity = LogSeverity.Error)
        => new(EntityId.CreateNew(), time, severity, "Import", message);

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "messages"));

    private static IReadOnlyList<string> Rows(IRenderedComponent<Options> page) => [.. page.FindAll("tbody tr").Select(row => row.TextContent)];
}
