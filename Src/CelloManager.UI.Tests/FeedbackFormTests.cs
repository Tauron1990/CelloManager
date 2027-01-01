// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>The entries of the menu and the form, which can be opened on every page.</summary>
public sealed class FeedbackFormTests : FeedbackTestContext
{
    private const string Hint = "Alle im Netzwerk können die Rückmeldung lesen. Bitte keine Kundendaten eintragen.";
    private const string Problem = "Was ist passiert?";
    private const string Submit = "Abschicken";
    private const string Confirmation = "Danke! Die Rückmeldung ist eingegangen.";

    [Fact]
    public void MenuNamesTheEntriesInTheirOrder()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        string[] entries = [.. layout.FindAll("nav a, nav button").Select(entry => entry.TextContent.Trim())];
        Assert.Equal(["E-Mails", "Melden", "Rückmeldungen", "Optionen"], entries[^4..]);
        Assert.Equal("Rückmeldungen", layout.Find("nav a[href='feedback']").TextContent.Trim());
    }

    [Fact]
    public void MenuCountsOnlyNewFeedback()
    {
        FeedbackEntry first = Entry("a");
        Feedback.Stored.AddOrUpdate([first, Entry("b"), Entry("c", FeedbackState.Accepted), Entry("d", FeedbackState.Done)]);
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        AssertLabel("Rückmeldungen (2)");

        Feedback.Stored.AddOrUpdate(first with { State = FeedbackState.Rejected });
        AssertLabel("Rückmeldungen (1)");
        Feedback.Stored.Clear();
        AssertLabel("Rückmeldungen");

        void AssertLabel(string expected) => layout.WaitForAssertion(() => Assert.Equal(expected, layout.Find("nav a[href='feedback']").TextContent.Trim()));
    }

    [Fact]
    public async Task FormShowsEverythingThatIsSent()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        ServerLog.Log.AddOrUpdate(
            Enumerable.Range(1, 6).Select(number => new LogEntry(EntityId.CreateNew(), now.AddMinutes(-number), LogSeverity.Warning, "Quelle", $"Nachricht {number}")));
        ServerLog.Log.AddOrUpdate(new LogEntry(EntityId.CreateNew(), now.AddMinutes(-1).AddSeconds(5), LogSeverity.Error, "Lang", new string('x', 500)));
        IRenderedComponent<MainLayout> layout = RenderPage("Orders", "Bestellungen");

        IElement form = await OpenForm(layout);

        Assert.Contains(Hint, form.TextContent, StringComparison.Ordinal);
        Assert.Equal("http://localhost/Orders", Services.GetRequiredService<NavigationManager>().Uri);
        await Button(form, "Technische Angaben, die mitgehen").ClickAsync();
        layout.WaitForAssertion(() => Assert.Contains("Nachricht 4", Dialog(layout, Hint).TextContent, StringComparison.Ordinal));
        await Field(layout, Dialog(layout, Hint), Problem).InputAsync("Text");
        string shown = Dialog(layout, Hint).TextContent;
        await Send(layout);

        FeedbackContext context = Assert.Single(Feedback.Submitted).Context;
        Assert.Equal(typeof(CelloManagerUI).Assembly.GetName().Version!.ToString(3), context.Version);
        Assert.Equal(("Bestellungen", "/Orders", "Edge 143 unter Windows"), (context.PageTitle, context.Address, context.Browser));
        Assert.Equal(5, context.Messages.Count);
        Assert.Equal((true, LogSeverity.Error, 200), (context.Messages[0].IsServer, context.Messages[0].Severity, context.Messages[0].Text.Length));
        Assert.Equal(["Quelle: Nachricht 1", "Quelle: Nachricht 2", "Quelle: Nachricht 3", "Quelle: Nachricht 4"], context.Messages.Skip(1).Select(message => message.Text));
        Assert.All(
            [context.Version, "Bestellungen (/Orders)", context.Browser, "Zeitpunkt: beim Abschicken", .. context.Messages.Select(message => message.Text)],
            text => Assert.Contains(text, shown, StringComparison.Ordinal));
        Assert.DoesNotContain("Nachricht 5", shown, StringComparison.Ordinal);
        Assert.Contains($"{now.AddMinutes(-2).ToOffset(TimeSpan.FromHours(13)):HH:mm} Server, Warnung: Quelle: Nachricht 2", shown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SubmittedFeedbackClosesTheFormAndIsConfirmed()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        IElement form = await OpenForm(layout);
        Assert.True(Radio(form, "Fehler").HasAttribute("checked"));
        await Radio(form, "Wunsch").ChangeAsync("on");
        const string text = "  Zeile 1\nZeile 2 <b>fett</b>  ";
        layout.WaitForAssertion(() => Assert.NotNull(Field(layout, Dialog(layout, Hint), "Was wünschst du dir?")));
        await Field(layout, Dialog(layout, Hint), "Was wünschst du dir?").InputAsync(text);
        await Field(layout, Dialog(layout, Hint), "Name (freiwillig)").InputAsync("Petra");

        await Send(layout);

        FeedbackSubmission submission = Assert.Single(Feedback.Submitted);
        Assert.Equal((FeedbackKind.Wish, text, "Petra"), (submission.Kind, submission.Text, submission.Name));
        AssertClosed(layout, Hint);
        layout.WaitForAssertion(() => Assert.Contains(Confirmation, layout.Markup, StringComparison.Ordinal));

        // The next form starts empty.
        IElement next = await OpenForm(layout);
        Assert.True(string.IsNullOrEmpty(Field(layout, next, Problem).GetAttribute("value")));
    }

    [Fact]
    public async Task InvalidInputIsExplainedAtTheFieldAndCannotBeSent()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await OpenForm(layout);
        AssertSubmit(layout, false);

        await Input(layout, Problem, "x");
        AssertSubmit(layout, true);
        await Input(layout, Problem, " ");
        AssertRejected(layout, "Bitte einen Text eingeben.");
        await Input(layout, Problem, new string('x', 4001));
        AssertRejected(layout, "Es sind höchstens 4.000 Zeichen erlaubt.");
        await Input(layout, Problem, new string('x', 4000));
        AssertSubmit(layout, true);
        await Input(layout, "Name (freiwillig)", new string('x', 51));
        AssertRejected(layout, "Es sind höchstens 50 Zeichen erlaubt.");
        Assert.Empty(Feedback.Submitted);
    }

    [Fact]
    public async Task FailedSubmissionKeepsTheInputAndCanBeRepeated()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await OpenForm(layout);
        await Input(layout, Problem, "Wichtig");
        Feedback.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Send(layout));

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal("Wichtig", Field(layout, Dialog(layout, Hint), Problem).GetAttribute("value"));
        Feedback.RequestError = null;
        Feedback.Rejection = new ErrorMessage("Rückmeldung", "Der Server lehnt das ab.");
        await Send(layout);
        layout.WaitForAssertion(() => Assert.Contains("Der Server lehnt das ab.", Dialog(layout, Hint).TextContent, StringComparison.Ordinal));
        Feedback.Rejection = null;
        await Send(layout);
        AssertClosed(layout, Hint);

        // The server recognizes the repetition by the id.
        Assert.Equal(3, Feedback.Submitted.Count);
        Assert.Single(Feedback.Submitted.Select(submission => submission.Id).Distinct());
    }

    [Fact]
    public async Task DoubleClickSendsOnlyOnce()
    {
        Feedback.Gate = new TaskCompletionSource();
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await OpenForm(layout);
        await Input(layout, Problem, "Einmal");
        AssertSubmit(layout, true);
        IElement button = Button(Dialog(layout, Hint), Submit);

        Task first = button.ClickAsync();
        Task second = Task.CompletedTask;
        try
        {
            second = button.ClickAsync();
        }
        catch (Bunit.Rendering.UnknownEventHandlerIdException)
        {
            // The button was already replaced by a disabled one.
        }

        AssertSubmit(layout, false);
        Feedback.Gate.SetResult();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        AssertClosed(layout, Hint);
        Assert.Single(Feedback.Submitted);
    }

    [Fact]
    public async Task CancelDiscardsTheInput()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        await OpenForm(layout);
        await Input(layout, Problem, "Doch nicht");

        await Button(Dialog(layout, Hint), "Abbrechen").ClickAsync();

        AssertClosed(layout, Hint);
        Assert.Empty(Feedback.Submitted);
    }

    private IRenderedComponent<MainLayout> RenderPage(string address, string title)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        Services.GetRequiredService<LayoutData>().PageTitle = title;
        return Render<MainLayout>();
    }

    private static async Task<IElement> OpenForm(IRenderedComponent<MainLayout> layout)
    {
        await Button(layout.Find("nav"), "Melden").ClickAsync();
        return Dialog(layout, Hint);
    }

    private static Task Input(IRenderedComponent<MainLayout> layout, string label, string text) => Field(layout, Dialog(layout, Hint), label).InputAsync(text);

    private static async Task Send(IRenderedComponent<MainLayout> layout)
    {
        AssertSubmit(layout, true);
        await Button(Dialog(layout, Hint), Submit).ClickAsync();
    }

    private static void AssertSubmit(IRenderedComponent<MainLayout> layout, bool isEnabled)
        => layout.WaitForAssertion(() => Assert.Equal(isEnabled, !Button(Dialog(layout, Hint), Submit).HasAttribute("disabled")));

    private static void AssertRejected(IRenderedComponent<MainLayout> layout, string message)
    {
        AssertSubmit(layout, false);
        layout.WaitForAssertion(() => Assert.Contains(message, Dialog(layout, Hint).TextContent, StringComparison.Ordinal));
    }
}
