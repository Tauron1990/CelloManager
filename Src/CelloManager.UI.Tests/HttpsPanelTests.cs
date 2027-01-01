// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Https;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The tab for HTTPS in the options and the notice on every page.</summary>
public sealed class HttpsPanelTests : FeedbackTestContext
{
    private const string Sha1 = "3A91C4000000000000000000000000000000C4AA";
    private const string Sha256 = "AB91C4000000000000000000000000000000000000000000000000000000C4BB";
    private const string SwitchLabel = "Andere Rechner dürfen auch HTTP verwenden";
    private const string FileLabel = "Zertifikatsdatei auf dem Server-PC";
    private const string DownloadLink = "a[href='api/https-manager/root-certificate'][download]";

    private static readonly DateTimeOffset End = new(2027, 4, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly HttpsStatus Running = new(HttpsState.Running, new HttpsSettings(true), "https://BUERO-PC:5001", null, new HttpsCertificate(true, End, Sha1, Sha256, []));
    private static readonly HttpsStatus OwnFile = new(
        HttpsState.Running, new HttpsSettings(true, 5001, "C:\\Zertifikate\\firma.pfx", null, true), "https://BUERO-PC:5001", null, new HttpsCertificate(false, End, null, null, []));

    public HttpsPanelTests() => Feedback.Access = FeedbackAccess.ServerPc;

    [Fact]
    public void ColleaguesSeeStateAddressAndSetupButNoControls()
    {
        Feedback.Access = FeedbackAccess.ReadOnly;
        Https.Current.OnNext(Running);

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "Eingeschaltet", "https://BUERO-PC:5001", "von CelloManager erstellt, gültig bis 01.04.2027, erneuert sich von selbst", "3A:91:C4:00", "AB:91:C4:00", "nur an dem PC, auf dem der Server läuft");
        Assert.All(HttpsGuide.Steps, step => AssertText(page, step));
        Assert.Single(Frame(page).QuerySelectorAll(DownloadLink));
        Assert.Empty(Frame(page).QuerySelectorAll("input"));
        AssertNoButton(page, "HTTPS einschalten", "Zertifikat ändern", "HTTPS ausschalten", "Neues Stammzertifikat erstellen");
    }

    [Theory]
    [InlineData(true, "startet dafür neu")]
    [InlineData(false, "von Hand neu zu starten")]
    public async Task TurningOnAsksAndNamesTheRestart(bool canRestart, string expected)
    {
        Https.Change(status => status with { CanRestart = canRestart });
        IRenderedComponent<Options> page = OpenPage();
        AssertText(page, "Ausgeschaltet");
        Assert.Empty(Frame(page).QuerySelectorAll(DownloadLink));
        Assert.Equal("5001", Field(page, Frame(page), "Port").GetAttribute("value"));

        await Click(page, "HTTPS einschalten");
        IElement dialog = Dialog(page, "HTTPS einschalten?");
        Assert.Contains(expected, dialog.TextContent, StringComparison.Ordinal);
        Assert.Contains("Firewall", dialog.TextContent, StringComparison.Ordinal);
        await Button(dialog, "Abbrechen").ClickAsync();
        AssertClosed(page, "HTTPS einschalten?");
        Assert.Empty(Https.Changes);

        await Click(page, "HTTPS einschalten");
        await Button(Dialog(page, "HTTPS einschalten?"), "Einschalten").ClickAsync();
        Assert.Equal(new HttpsInput(5001), Assert.Single(Https.Inputs));
    }

    [Theory]
    [InlineData(HttpsRestart.ByHand, "neu starten")]
    [InlineData(HttpsRestart.Running, "startet gerade neu")]
    public void WaitingForTheRestartIsShown(HttpsRestart restart, string expected)
    {
        Https.Current.OnNext(new HttpsStatus(HttpsState.Off, new HttpsSettings(true), Restart: restart));

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, expected);
        if(restart == HttpsRestart.Running) AssertNoButton(page, "HTTPS ausschalten", "HTTPS einschalten");
        else Button(Frame(page), "HTTPS ausschalten");
    }

    [Fact]
    public async Task OwnFileIsSentAndEveryReasonStandsAtItsField()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Radio(Frame(page), "Eigene Datei").ChangeAsync(new() { Value = true });
        Assert.True(Button(Frame(page), "HTTPS einschalten").HasAttribute("disabled"));
        await Enter(page, FileLabel, "C:\\x.pem");
        await Enter(page, "Schlüsseldatei", "C:\\x.key");
        await Enter(page, "Passwort", "geheim");
        await Enter(page, "Port", "5443");
        Assert.Equal("password", Field(page, Frame(page), "Passwort").GetAttribute("type"));

        foreach ((HttpsField field, string label) in new[] { (HttpsField.CertificateFile, FileLabel), (HttpsField.KeyFile, "Schlüsseldatei"), (HttpsField.Password, "Passwort"), (HttpsField.Port, "Port") })
        {
            Https.Answer = HttpsResult.Rejected($"Grund {field}", field);
            await Click(page, "HTTPS einschalten");
            await Button(Dialog(page, "HTTPS einschalten?"), "Einschalten").ClickAsync();
            page.WaitForAssertion(() => Assert.Equal("true", Field(page, Frame(page), label).GetAttribute("aria-invalid")));
            AssertText(page, $"Grund {field}");
        }

        Assert.All(Https.Inputs, input => Assert.Equal(new HttpsInput(5443, "C:\\x.pem", "C:\\x.key", "geheim"), input));
        // The input stays for the correction, and a change removes the old reason.
        await Enter(page, "Port", "5444");
        page.WaitForAssertion(() => Assert.DoesNotContain("Grund", Frame(page).TextContent, StringComparison.Ordinal));
        Assert.Equal("C:\\x.pem", Field(page, Frame(page), FileLabel).GetAttribute("value"));
    }

    [Fact]
    public async Task ChangingTheCertificateNeedsNoQuestionAndKeepsThePassword()
    {
        Https.Current.OnNext(OwnFile);
        IRenderedComponent<Options> page = OpenPage();
        AssertText(page, "eigene Datei, gültig bis 01.04.2027", "C:\\Zertifikate\\firma.pfx", "gesetzt");
        Assert.Empty(Frame(page).QuerySelectorAll(DownloadLink));
        AssertNoButton(page, "Neues Stammzertifikat erstellen");

        await Click(page, "Zertifikat ändern");
        page.WaitForAssertion(() => Assert.True(string.IsNullOrEmpty(Field(page, Frame(page), "Passwort").GetAttribute("value"))));
        await Click(page, "Speichern");
        Assert.Equal(new HttpsInput(5001, "C:\\Zertifikate\\firma.pfx", KeepPassword: true), Assert.Single(Https.Inputs));

        await Click(page, "Zertifikat ändern");
        await Enter(page, FileLabel, "C:\\andere.pfx");
        await Click(page, "Speichern");
        Assert.Equal(new HttpsInput(5001, "C:\\andere.pfx"), Https.Inputs[1]);
        Assert.Null(FindDialog(page, "?"));

        // Another port needs a restart.
        await Click(page, "Zertifikat ändern");
        await Radio(Frame(page), "Von CelloManager erstellen").ChangeAsync(new() { Value = true });
        await Enter(page, "Port", "5002");
        await Click(page, "Speichern");
        await Button(Dialog(page, "Port"), "Ändern").ClickAsync();
        Assert.Equal(new HttpsInput(5002), Https.Inputs[2]);
    }

    [Fact]
    public async Task ClosingHttpAsksAndOpeningDoesNot()
    {
        Https.Current.OnNext(Running);
        IRenderedComponent<Options> page = OpenPage();
        Assert.True(IsOn(page));

        await Switch(page, false);
        Assert.Contains("gehen dort verloren", Dialog(page, "HTTP für andere Rechner abschalten?").TextContent, StringComparison.Ordinal);
        Assert.Empty(Https.Changes);
        await Button(Dialog(page, "HTTP für andere Rechner abschalten?"), "Abbrechen").ClickAsync();
        page.WaitForAssertion(() => Assert.True(IsOn(page)));

        await Switch(page, false);
        await Button(Dialog(page, "HTTP für andere Rechner abschalten?"), "Abschalten").ClickAsync();
        Assert.Equal(["SetAllowHttp False"], Https.Changes);
        Https.Change(status => status with { Settings = status.Settings with { AllowHttp = false } });
        page.WaitForAssertion(() => Assert.False(IsOn(page)));

        await Switch(page, true);
        Assert.Equal(["SetAllowHttp False", "SetAllowHttp True"], Https.Changes);
    }

    [Fact]
    public void FaultIsNamedAndHttpCanOnlyBeOpened()
    {
        Https.Current.OnNext(Running with { State = HttpsState.Faulted, Problem = "Der Port ist belegt." });
        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "gestört", "Der Port ist belegt.");
        Assert.True(SwitchInput(page).HasAttribute("disabled"));
        Https.Change(status => status with { Settings = status.Settings with { AllowHttp = false } });

        page.WaitForAssertion(() => Assert.False(SwitchInput(page).HasAttribute("disabled")));
    }

    [Fact]
    public async Task TurningOffAndANewRootCertificateAskBefore()
    {
        Https.Current.OnNext(Running);
        IRenderedComponent<Options> page = OpenPage();

        await Click(page, "HTTPS ausschalten");
        Assert.Contains("wieder HTTP verwenden", Dialog(page, "HTTPS ausschalten?").TextContent, StringComparison.Ordinal);
        await Button(Dialog(page, "HTTPS ausschalten?"), "Ausschalten").ClickAsync();
        AssertClosed(page, "HTTPS ausschalten?");
        await Click(page, "Neues Stammzertifikat erstellen");
        Assert.Contains("alle PCs neu einzurichten", Dialog(page, "Neues Stammzertifikat erstellen?").TextContent, StringComparison.Ordinal);
        await Button(Dialog(page, "Neues Stammzertifikat erstellen?"), "Neu erstellen").ClickAsync();

        Assert.Equal(["TurnOff", "CreateRootCertificate"], Https.Changes);
    }

    [Fact]
    public void ConfigurationLocksTheTab()
    {
        Https.Current.OnNext(OwnFile with { IsFixed = true });

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "Konfiguration des Servers", "C:\\Zertifikate\\firma.pfx", "gesetzt");
        Assert.Empty(Frame(page).QuerySelectorAll("input"));
        AssertNoButton(page, "Zertifikat ändern", "HTTPS ausschalten");
    }

    [Fact]
    public void ContainerPointsToTheConfiguration()
    {
        Feedback.Access = FeedbackAccess.Container;

        IRenderedComponent<Options> page = OpenPage();

        AssertText(page, "Ausgeschaltet", "Im Container");
        AssertNoButton(page, "HTTPS einschalten");
    }

    [Fact]
    public void UncoveredNamesAreNamed()
    {
        Https.Current.OnNext(Running with { Certificate = Running.Certificate! with { UncoveredNames = ["NEUER-PC", "cello.example"] } });
        IRenderedComponent<Options> page = OpenPage();
        AssertText(page, "NEUER-PC, cello.example");

        Https.Current.OnNext(OwnFile with { Certificate = OwnFile.Certificate! with { UncoveredNames = ["BUERO-PC"] } });

        AssertText(page, "nicht für den Rechnernamen BUERO-PC");
    }

    [Fact]
    public async Task InputSurvivesAChangeInAnotherBrowser()
    {
        Https.Current.OnNext(Running);
        IRenderedComponent<Options> page = OpenPage();
        await Click(page, "Zertifikat ändern");
        await Enter(page, "Port", "5999");

        Https.Change(status => status with { Settings = status.Settings with { AllowHttp = false }, Address = "https://NEU:5001" });

        AssertText(page, "https://NEU:5001");
        Assert.Equal("5999", Field(page, Frame(page), "Port").GetAttribute("value"));
    }

    [Fact]
    public async Task FailedRequestAndForbiddenChangeAreReported()
    {
        Https.Current.OnNext(Running);
        IRenderedComponent<Options> page = OpenPage();
        Https.RequestError = new HttpRequestException("Server nicht erreichbar");
        await Click(page, "HTTPS ausschalten");
        ErrorMessage error = await ReportedError(() => Button(Dialog(page, "HTTPS ausschalten?"), "Ausschalten").ClickAsync());
        Assert.Equal("Server nicht erreichbar", error.Message);

        Https.RequestError = null;
        Https.Answer = HttpsResult.Forbidden;
        await Click(page, "HTTPS ausschalten");
        await Button(Dialog(page, "HTTPS ausschalten?"), "Ausschalten").ClickAsync();

        AssertText(page, "Das ist nur an dem PC möglich");
    }

    [Theory]
    [InlineData(false, false, "Das Zertifikat für HTTPS läuft am 01.04.2027 ab.")]
    [InlineData(true, false, "Das Zertifikat für HTTPS ist am 01.04.2027 abgelaufen.")]
    [InlineData(false, true, "Das Stammzertifikat von CelloManager läuft am 01.04.2027 ab.")]
    public void ExpiryIsAnnouncedOnEveryPageForEverybody(bool isExpired, bool isRoot, string expected)
    {
        Feedback.Access = FeedbackAccess.ReadOnly;
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        Https.Current.OnNext(Running);
        Assert.Empty(layout.FindAll("a[href='options/https']"));

        Https.Change(status => status with { Expiry = new HttpsExpiry(End, isExpired, isRoot) });

        layout.WaitForAssertion(() => Assert.Contains(expected, layout.Markup, StringComparison.Ordinal));
        Assert.Single(layout.FindAll("a[href='options/https']"));
        Https.Change(status => status with { Expiry = null });
        layout.WaitForAssertion(() => Assert.Empty(layout.FindAll("a[href='options/https']")));
    }

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "https"));

    private static IElement Frame(IRenderedComponent<Options> page)
    {
        IElement tab = Assert.Single(page.FindAll("[role=tab]"), tab => tab.TextContent.Trim() == "HTTPS");
        return page.Find($"[role=tabpanel][aria-labelledby='{tab.Id}']");
    }

    private static async Task Click(IRenderedComponent<Options> page, string text)
    {
        page.WaitForAssertion(() => Assert.False(Button(Frame(page), text).HasAttribute("disabled")));
        await Button(Frame(page), text).ClickAsync();
    }

    private static Task Enter(IRenderedComponent<Options> page, string label, string value) => Field(page, Frame(page), label).InputAsync(value);

    private static IElement SwitchInput(IRenderedComponent<Options> page)
        => Assert.Single(Frame(page).QuerySelectorAll("label"), label => label.TextContent.Trim() == SwitchLabel).QuerySelector("input") ?? page.Find("[role=switch]");

    private static bool IsOn(IRenderedComponent<Options> page) => SwitchInput(page).HasAttribute("checked");

    private static Task Switch(IRenderedComponent<Options> page, bool isOn) => SwitchInput(page).ChangeAsync(new() { Value = isOn });

    private static void AssertText(IRenderedComponent<Options> page, params string[] expected)
        => page.WaitForAssertion(() => Assert.All(expected, text => Assert.Contains(text, Frame(page).TextContent, StringComparison.Ordinal)));

    private static void AssertNoButton(IRenderedComponent<Options> page, params string[] texts)
        => Assert.DoesNotContain(Frame(page).QuerySelectorAll("button"), button => texts.Contains(button.TextContent.Trim(), StringComparer.Ordinal));
}
