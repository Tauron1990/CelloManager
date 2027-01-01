// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Flare.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>The page with all feedback, for colleagues and on the PC of the server.</summary>
public sealed class FeedbackPageTests : FeedbackTestContext
{
    private const string Open = "Offen";
    private const string Closed = "Abgeschlossen";
    private const string EditTitle = "Rückmeldung bearbeiten";
    private const string DeleteTitle = "Rückmeldung löschen?";
    private const string TextView = ".feedback-text";

    private static readonly string[] ChangeButtons = ["Bearbeiten", "Text anzeigen", "Löschen"];

    [Fact]
    public void PageHasItsAddressAndTitle()
    {
        Assert.Equal("/feedback", Assert.Single(typeof(FeedbackPage).GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>()).Template);

        Render<FeedbackPage>();

        Assert.Equal("Rückmeldungen", Services.GetRequiredService<LayoutData>().PageTitle);
    }

    [Fact]
    public void WithoutFeedbackBothTabsShowAHint()
    {
        IRenderedComponent<FeedbackPage> page = Render<FeedbackPage>();

        page.WaitForAssertion(() => Assert.Contains("Keine offenen Rückmeldungen", Panel(page, Open).TextContent, StringComparison.Ordinal));
        Assert.Contains("Keine abgeschlossenen Rückmeldungen", Panel(page, Closed).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void TabsSeparateOpenAndClosedFeedbackWithTheNewestFirst()
    {
        Feedback.Stored.AddOrUpdate(
        [
            Entry("Text-A", FeedbackState.New, 1), Entry("Text-B", FeedbackState.Accepted, 3), Entry("Text-C", FeedbackState.New, 2),
            Entry("Text-D", FeedbackState.Done, 1), Entry("Text-E", FeedbackState.Rejected, 2),
        ]);

        IRenderedComponent<FeedbackPage> page = Render<FeedbackPage>();

        page.WaitForAssertion(() => Assert.Equal(["Text-B", "Text-C", "Text-A"], FindTexts(page, Open)));
        Assert.Equal(["Text-E", "Text-D"], FindTexts(page, Closed));
        Assert.Contains("Fehler · Angenommen", Panel(page, Open).TextContent, StringComparison.Ordinal);
        Assert.Contains("Fehler · Neu", Panel(page, Open).TextContent, StringComparison.Ordinal);
        Assert.Contains("Fehler · Erledigt", Panel(page, Closed).TextContent, StringComparison.Ordinal);
        Assert.Contains("Fehler · Abgelehnt", Panel(page, Closed).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CardShowsEverythingExactlyAsEntered()
    {
        const string text = "  Zeile 1\n\tZeile 2 <script>alert(1)</script> & „ü“  ";
        FeedbackMessage message = new(Time.AddMinutes(-2), true, LogSeverity.Warning, "Quelle: <i>Text</i>");
        FeedbackMessage older = new(Time.AddDays(-1), false, LogSeverity.Error, "Älter");
        Feedback.Stored.AddOrUpdate(Entry(text, messages: [message, older]) with { Kind = FeedbackKind.Wish, Name = "Petra", Answer = "Kommt <b>bald</b>" });

        IRenderedComponent<FeedbackPage> page = Render<FeedbackPage>();
        page.WaitForAssertion(() => Assert.Contains("Petra", Panel(page, Open).TextContent, StringComparison.Ordinal));
        await Button(Panel(page, Open), "Technische Angaben").ClickAsync();
        page.WaitForAssertion(() => Assert.Contains("Edge 143 unter Windows", Panel(page, Open).TextContent, StringComparison.Ordinal));

        IElement panel = Panel(page, Open);
        IElement shown = Assert.Single(panel.QuerySelectorAll("*"), element => element.TextContent == text && element.ChildElementCount == 0);
        Assert.Contains("white-space: pre-wrap", shown.GetAttribute("style"), StringComparison.Ordinal);
        Assert.Empty(panel.QuerySelectorAll("script, b, i"));
        // The browser is 13 hours ahead.
        Assert.All(
            [
                "Wunsch · Neu", "01.01.2027 07:40", "Petra", "Antwort: Kommt <b>bald</b>", "3.2.0", "Bestellungen (/Orders)",
                "07:38 Server, Warnung: Quelle: <i>Text</i>", "31.12.2026 07:40 Browser, Fehler: Älter",
            ],
            expected => Assert.Contains(expected, panel.TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void ChangesAppearWithoutReloading()
    {
        IRenderedComponent<FeedbackPage> page = Render<FeedbackPage>();
        page.WaitForAssertion(() => Assert.Contains("Keine offenen", page.Markup, StringComparison.Ordinal));
        FeedbackEntry entry = Entry("Text-A");

        Feedback.Stored.AddOrUpdate(entry);
        page.WaitForAssertion(() => Assert.Equal(["Text-A"], FindTexts(page, Open)));
        Feedback.Stored.AddOrUpdate(entry with { State = FeedbackState.Done });
        page.WaitForAssertion(() => Assert.Equal(["Text-A"], FindTexts(page, Closed)));
        Assert.Empty(FindTexts(page, Open));
        Feedback.Stored.Clear();
        page.WaitForAssertion(() => Assert.Empty(FindTexts(page, Closed)));
    }

    [Theory]
    [InlineData(FeedbackAccess.ReadOnly, null)]
    [InlineData(FeedbackAccess.Proxy, "Proxy")]
    [InlineData(FeedbackAccess.Container, "Container")]
    public void ColleaguesSeeNoButtonsAndTheReasonIfThereIsOne(FeedbackAccess access, string? reason)
    {
        Feedback.Access = access;
        Feedback.Stored.AddOrUpdate(Entry("Text-A"));

        IRenderedComponent<FeedbackPage> page = Render<FeedbackPage>();

        page.WaitForAssertion(() => Assert.Equal(["Text-A"], FindTexts(page, Open)));
        Assert.DoesNotContain(page.FindAll("button"), button => ChangeButtons.Contains(button.TextContent.Trim()));
        if(reason is null)
        {
            Assert.Empty(page.FindAll(".flare-alert"));
        }
        else
        {
            page.WaitForAssertion(() => Assert.Contains(reason, Assert.Single(page.FindAll(".flare-alert")).TextContent, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task UnknownAccessShowsNoButtonsAndIsReported()
    {
        Feedback.Access = FeedbackAccess.ServerPc;
        Feedback.Stored.AddOrUpdate(Entry("Text-A"));
        Feedback.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<FeedbackPage> page = null!;

        ErrorMessage error = await ReportedError(() =>
                                                 {
                                                     page = Render<FeedbackPage>();
                                                     return Task.CompletedTask;
                                                 });

        Assert.Equal("Server nicht erreichbar", error.Message);
        page.WaitForAssertion(() => Assert.Equal(["Text-A"], FindTexts(page, Open)));
        Assert.DoesNotContain(page.FindAll("button"), button => ChangeButtons.Contains(button.TextContent.Trim()));
    }

    [Fact]
    public async Task StateAndAnswerCanBeChanged()
    {
        FeedbackEntry entry = Entry("Text-A") with { Answer = "Bisher" };
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(entry);
        IElement dialog = await Click(page, "Bearbeiten", EditTitle);
        Assert.True(Radio(dialog, "Neu").HasAttribute("checked"));
        Assert.Equal("Bisher", Field(page, dialog, "Antwort (freiwillig)").GetAttribute("value"));

        await Radio(dialog, "Erledigt").ChangeAsync("on");
        await Field(page, Dialog(page, EditTitle), "Antwort (freiwillig)").InputAsync(new string('x', 1001));
        page.WaitForAssertion(() => Assert.True(Button(Dialog(page, EditTitle), "Speichern").HasAttribute("disabled")));
        Assert.Contains("Es sind höchstens 1.000 Zeichen erlaubt.", Dialog(page, EditTitle).TextContent, StringComparison.Ordinal);
        await Field(page, Dialog(page, EditTitle), "Antwort (freiwillig)").InputAsync("Fertig");
        page.WaitForAssertion(() => Assert.False(Button(Dialog(page, EditTitle), "Speichern").HasAttribute("disabled")));
        await Button(Dialog(page, EditTitle), "Speichern").ClickAsync();

        AssertClosed(page, EditTitle);
        FeedbackEntry stored = Assert.Single(Feedback.Stored.Items);
        Assert.Equal((FeedbackState.Done, "Fertig"), (stored.State, stored.Answer));
    }

    [Fact]
    public async Task SavingDeletedFeedbackExplainsIt()
    {
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A"));
        await Click(page, "Bearbeiten", EditTitle);
        Feedback.Stored.Clear();

        await Button(Dialog(page, EditTitle), "Speichern").ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("gibt es nicht mehr", Dialog(page, EditTitle).TextContent, StringComparison.Ordinal));
        Assert.Empty(Feedback.Stored.Items);
    }

    /// <summary>The address of the PC can change while the page is open.</summary>
    [Fact]
    public async Task ForbiddenChangeIsExplained()
    {
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A"));
        await Click(page, "Bearbeiten", EditTitle);
        Feedback.Access = FeedbackAccess.ReadOnly;

        await Button(Dialog(page, EditTitle), "Speichern").ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("auf dem der Server läuft", Dialog(page, EditTitle).TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task DeletingAsksFirst()
    {
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A"));
        IElement dialog = await Click(page, "Löschen", DeleteTitle);
        Assert.Contains("endgültig", dialog.TextContent, StringComparison.Ordinal);
        await Button(dialog, "Abbrechen").ClickAsync();
        AssertClosed(page, DeleteTitle);
        Assert.Single(Feedback.Stored.Items);

        await Button(await Click(page, "Löschen", DeleteTitle), "Löschen").ClickAsync();

        AssertClosed(page, DeleteTitle);
        Assert.Empty(Feedback.Stored.Items);
        page.WaitForAssertion(() => Assert.Empty(FindTexts(page, Open)));
    }

    [Fact]
    public async Task LargeTextIsBlackOnWhiteAndNeverContainsTheName()
    {
        FeedbackMessage message = new(Time.AddMinutes(-2), true, LogSeverity.Warning, "Quelle: Text");
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A\n<b>Zeile 2</b>", messages: message) with { Name = "Petra" });

        await Button(Panel(page, Open), "Text anzeigen").ClickAsync();

        page.WaitForAssertion(() => page.Find(TextView));
        IElement view = page.Find(TextView);
        Assert.Equal(
            "FEHLER · Version 3.2.0 · Seite Bestellungen\n\nText-A\n<b>Zeile 2</b>\n\nLetzte Meldungen:\n07:38 Server, Warnung: Quelle: Text",
            view.TextContent);
        Assert.All(["background: #fff", "color: #000", "white-space: pre-wrap"], style => Assert.Contains(style, view.GetAttribute("style"), StringComparison.Ordinal));
        Assert.DoesNotContain("Petra", view.Closest("[role=dialog]")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChangedTextIsCopiedButNotStored()
    {
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A"));
        IElement dialog = await OpenText(page);
        await Button(dialog, "Text bearbeiten").ClickAsync();
        page.WaitForAssertion(() => page.Find("[role=dialog] textarea"));
        await page.Find("[role=dialog] textarea").InputAsync("Gekürzt\n<b>x</b>");
        await Button(page.Find("[role=dialog] textarea").Closest("[role=dialog]")!, "Fertig").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("Gekürzt\n<b>x</b>", page.Find(TextView).TextContent));

        await Button(TextDialog(page), "Kopieren").ClickAsync();

        Assert.Equal("Gekürzt\n<b>x</b>", Browser.Clipboard);
        notifications.WaitForAssertion(() => Assert.Contains("Der Text wurde kopiert.", notifications.Markup, StringComparison.Ordinal));
        Assert.Equal("Text-A", Assert.Single(Feedback.Stored.Items).Text);
        await Button(TextDialog(page), "Schließen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(TextView)));
        await OpenText(page);
        Assert.Equal("FEHLER · Version 3.2.0 · Seite Bestellungen\n\nText-A", page.Find(TextView).TextContent);
    }

    [Fact]
    public async Task WithoutClipboardTheButtonIsMissing()
    {
        Browser.HasClipboard = false;
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A"));

        IElement dialog = await OpenText(page);

        Assert.DoesNotContain(dialog.QuerySelectorAll("button"), button => button.TextContent.Trim() == "Kopieren");
        Assert.Contains("user-select: text", page.Find(TextView).GetAttribute("style"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RefusedCopyIsNotConfirmed()
    {
        Browser.AllowsCopy = false;
        IRenderedComponent<FlareSnackbarProvider> notifications = Render<FlareSnackbarProvider>();
        IRenderedComponent<FeedbackPage> page = OpenOnServerPc(Entry("Text-A"));

        await Button(await OpenText(page), "Kopieren").ClickAsync();

        notifications.WaitForAssertion(() => Assert.Contains("nicht erlaubt", notifications.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("wurde kopiert", notifications.Markup, StringComparison.Ordinal);
    }

    private IRenderedComponent<FeedbackPage> OpenOnServerPc(FeedbackEntry entry)
    {
        Feedback.Access = FeedbackAccess.ServerPc;
        Feedback.Stored.AddOrUpdate(entry);
        IRenderedComponent<FeedbackPage> page = Render<FeedbackPage>();
        page.WaitForAssertion(() => Assert.All(ChangeButtons, text => Button(Panel(page, Open), text)));
        return page;
    }

    private static async Task<IElement> Click(IRenderedComponent<FeedbackPage> page, string button, string title)
    {
        await Button(Panel(page, Open), button).ClickAsync();
        return Dialog(page, title);
    }

    private static async Task<IElement> OpenText(IRenderedComponent<FeedbackPage> page)
    {
        await Button(Panel(page, Open), "Text anzeigen").ClickAsync();
        page.WaitForAssertion(() => page.Find(TextView));
        return TextDialog(page);
    }

    private static IElement TextDialog(IRenderedComponent<FeedbackPage> page) => page.Find(TextView).Closest("[role=dialog]")!;

    private static IElement Panel(IRenderedComponent<FeedbackPage> page, string tab)
        => page.Find($"[role=tabpanel][aria-labelledby='{Assert.Single(page.FindAll("[role=tab]"), candidate => candidate.TextContent.Trim() == tab).Id}']");

    private static string[] FindTexts(IRenderedComponent<FeedbackPage> page, string tab)
        => [.. Panel(page, tab).QuerySelectorAll("*").Where(element => element.ChildElementCount == 0 && element.TextContent.StartsWith("Text-", StringComparison.Ordinal)).Select(element => element.TextContent)];
}
