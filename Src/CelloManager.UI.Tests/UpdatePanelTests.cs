// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class UpdatePanelTests : EditorTestContext
{
    private const string CheckButton = "Jetzt prüfen";
    private const string InstallButton = "Jetzt aktualisieren";
    private const string PageUrl = "https://github.com/Tauron1990/CelloManager/releases/tag/v99.10.0";

    private static readonly DateTimeOffset Time = new(2026, 12, 31, 10, 20, 0, TimeSpan.Zero);
    private static readonly UpdateRelease Release = new("99.10.0", "### Neu\n- Erste Zeile\n- <b id=\"fremd\">Zweite</b><script>alert(1)</script>", Time, PageUrl);

    [Fact]
    public void WithoutACheckOnlyTheInstalledVersionIsKnown()
    {
        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, FakeUpdateManager.ClientVersion, "Noch nicht geprüft");
        Assert.DoesNotContain("neuesten Stand", Text(page), StringComparison.Ordinal);
        Assert.Empty(Buttons(page, InstallButton));
    }

    [Fact]
    public void CurrentVersionIsConfirmedAfterACheck()
    {
        Updates.Change(status => status with { LastCheck = Time });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "neuesten Stand", LocalTime(Time));
        Assert.Empty(Buttons(page, InstallButton));
    }

    [Fact]
    public void AvailableVersionIsShownWithItsChanges()
    {
        IRenderedComponent<Options> page = OpenPage();

        Updates.Change(status => status with { LastCheck = Time, Available = Release });

        AssertText(page, FakeUpdateManager.ClientVersion, "99.10.0", "Erste Zeile", LocalTime(Time));
        Assert.DoesNotContain("neuesten Stand", Text(page), StringComparison.Ordinal);
        Assert.Single(Buttons(page, InstallButton));
    }

    [Fact]
    public void HtmlInTheChangesIsShownAsText()
    {
        Updates.Change(status => status with { Available = Release });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "<b id=\"fremd\">Zweite</b><script>alert(1)</script>");
        Assert.Empty(page.FindAll("#fremd"));
        Assert.Empty(page.FindAll("script"));
    }

    [Fact]
    public void FailedCheckIsShownTogetherWithTheLastResult()
    {
        Updates.Change(status => status with { LastCheck = Time, Available = Release, CheckError = "GitHub ist nicht erreichbar." });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "GitHub ist nicht erreichbar.", "99.10.0");
    }

    [Fact]
    public void FailedCheckWithoutAResultDoesNotClaimToBeUpToDate()
    {
        Updates.Change(status => status with { LastCheck = Time, CheckError = "GitHub ist nicht erreichbar." });

        Assert.DoesNotContain("neuesten Stand", Text(OpenPage()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckIsSentToTheServer()
    {
        IRenderedComponent<Options> page = OpenPage();

        await Assert.Single(Buttons(page, CheckButton)).ClickAsync();

        Assert.Equal(1, Updates.Checks);
    }

    [Fact]
    public async Task InstallationNeedsAConfirmation()
    {
        Updates.Change(status => status with { Available = Release });
        IRenderedComponent<Options> page = OpenPage();

        await Assert.Single(Buttons(page, InstallButton)).ClickAsync();
        Assert.Equal(0, Updates.Installations);
        string question = page.Find("[role=dialog]").TextContent;
        Assert.Contains("nicht erreichbar", question, StringComparison.Ordinal);
        Assert.Contains("gespeichert", question, StringComparison.Ordinal);

        await Button(page.Find("[role=dialog]"), "Abbrechen").ClickAsync();
        Assert.Equal(0, Updates.Installations);

        await Assert.Single(Buttons(page, InstallButton)).ClickAsync();
        await Button(page.Find("[role=dialog]"), "Aktualisieren").ClickAsync();
        Assert.Equal(1, Updates.Installations);
    }

    [Fact]
    public async Task RejectionOfTheServerIsShown()
    {
        Updates.Change(status => status with { Available = Release });
        Updates.Rejection = new ErrorMessage("Aktualisierung", "Es ist keine neue Version verfügbar.");
        IRenderedComponent<Options> page = OpenPage();

        await Assert.Single(Buttons(page, InstallButton)).ClickAsync();
        await Button(page.Find("[role=dialog]"), "Aktualisieren").ClickAsync();

        AssertText(page, "Es ist keine neue Version verfügbar.");
    }

    [Fact]
    public async Task UnreachableServerIsReported()
    {
        Updates.RequestError = new HttpRequestException("offline");
        IRenderedComponent<Options> page = OpenPage();

        ErrorMessage error = await ReportedError(() => Assert.Single(Buttons(page, CheckButton)).ClickAsync());

        Assert.Contains("offline", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(UpdateStep.Downloading, "42")]
    [InlineData(UpdateStep.Verifying, "geprüft")]
    [InlineData(UpdateStep.Extracting, "entpackt")]
    [InlineData(UpdateStep.Restarting, "neu gestartet")]
    public void RunningInstallationReplacesTheButton(UpdateStep step, string expected)
    {
        Updates.Change(status => status with { Available = Release, Step = step, Progress = 42 });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, expected);
        Assert.NotEmpty(Panel(page).QuerySelectorAll("[role=progressbar]"));
        Assert.Empty(Buttons(page, InstallButton));
    }

    [Fact]
    public void FailedInstallationCanBeRepeated()
    {
        Updates.Change(status => status with { Available = Release, InstallError = "Die Prüfsumme ist falsch." });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "Die Prüfsumme ist falsch.");
        Assert.Single(Buttons(page, InstallButton));
    }

    // The server sends this state if its setting Update:Enabled is false.
    [Fact]
    public void DisabledUpdatesAreExplainedWithoutAnOffer()
    {
        const string reason = "Die Aktualisierung ist auf diesem Server abgeschaltet.";
        Updates.Change(status => status with { InstallError = reason });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, reason, "Noch nicht geprüft");
        Assert.DoesNotContain("neuesten Stand", Text(page), StringComparison.Ordinal);
        Assert.Empty(Buttons(page, InstallButton));
    }

    [Theory]
    [InlineData(UpdateObstacle.NotStartedByScript, "CelloManager starten.cmd")]
    [InlineData(UpdateObstacle.StartScriptOutdated, "von Hand")]
    public void ObstacleIsExplainedWithALinkToTheDownload(UpdateObstacle obstacle, string expected)
    {
        Updates.Change(status => status with { Available = Release, Obstacle = obstacle });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "99.10.0", expected);
        Assert.Empty(Buttons(page, InstallButton));
        Assert.Single(Panel(page).QuerySelectorAll($"a[href='{PageUrl}']"));
    }

    // The browser may run on another system than the server.
    [Fact]
    public void ObstacleNamesTheStartScriptOfTheServer()
    {
        Updates.Change(status => status with { Available = Release, Obstacle = UpdateObstacle.NotStartedByScript, StartScriptName = "cellomanager-starten.sh" });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "cellomanager-starten.sh");
        Assert.DoesNotContain("starten.cmd", Text(page), StringComparison.Ordinal);
    }

    [Fact]
    public void FailedUpdateStaysVisibleAndCanBeRepeatedByHand()
    {
        Updates.Change(status => status with { Available = Release, LastUpdate = new UpdateResult("99.10.0", Time, "Die neue Version wurde nicht bereit.") });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "99.10.0", "Die neue Version wurde nicht bereit.", LocalTime(Time));
        Assert.Single(Buttons(page, InstallButton));
    }

    [Fact]
    public void SuccessfulUpdateIsShown()
    {
        Updates.Change(status => status with { LastUpdate = new UpdateResult(FakeUpdateManager.ClientVersion, Time) });

        AssertText(OpenPage(), "erfolgreich", LocalTime(Time));
    }

    private static string LocalTime(DateTimeOffset time) => time.ToLocalTime().ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "update"));

    private static IElement Panel(IRenderedComponent<Options> page)
    {
        IElement tab = Assert.Single(page.FindAll("[role=tab]"), candidate => candidate.TextContent.Trim() == "Aktualisierung");
        return page.Find($"[role=tabpanel][aria-labelledby='{tab.Id}']");
    }

    private static string Text(IRenderedComponent<Options> page) => Panel(page).TextContent;

    private static IElement[] Buttons(IRenderedComponent<Options> page, string text)
        => [.. Panel(page).QuerySelectorAll("button").Where(button => button.TextContent.Trim() == text)];

    private static void AssertText(IRenderedComponent<Options> page, params string[] expected)
        => page.WaitForAssertion(() => Assert.All(expected, text => Assert.Contains(text, Text(page), StringComparison.Ordinal)));
}
