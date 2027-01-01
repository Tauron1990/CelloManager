// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MailTemplatesPageTests : MailTemplateTestContext
{
    private const string Create = "Neue Vorlage";
    private const string Empty = "Noch keine Vorlagen";
    private const string Unreadable = "nicht lesbar";

    [Fact]
    public void MenuShowsThePageBetweenTheGroupAndTheOptions()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        string[] links = [.. layout.FindAll("a[href]").Select(link => link.GetAttribute("href")!)];
        IElement mails = layout.Find("a[href='emails']");

        Assert.Equal(["Orders", "emails", "feedback", "options"], links[^4..]);
        Assert.Equal("E-Mails", mails.TextContent.Trim());
        Assert.Same(layout.Find("a[href='options']").ParentElement, mails.ParentElement);
        Assert.Equal("/emails", typeof(Emails).GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>().Single().Template);
    }

    [Fact]
    public void TemplatesAreShownAsCardsSortedByName()
    {
        MailTemplates.Show(Template("reinigung", ""), Template("Zubehör"), Template("Öle", "oel@example.com"), Template("Büro", "buero@example.com"));

        IRenderedComponent<Emails> page = Render<Emails>();

        Assert.Equal(["Büro", "Öle", "reinigung", "Zubehör"], CardNames(page));
        string text = PageText(page);
        Assert.Contains("buero@example.com", text, StringComparison.Ordinal);
        Assert.Contains("kein Empfänger", text, StringComparison.Ordinal);
        Assert.DoesNotContain(Empty, text, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutTemplatesAHintExplainsTheFirstOne()
    {
        IRenderedComponent<Emails> page = Render<Emails>();

        AssertText(page, Empty);
        AssertText(page, "„Neue Vorlage“");
        AssertDisabled(page, Create, false);
    }

    [Fact]
    public void ChangesOfOtherBrowsersAppearWithoutReloading()
    {
        IRenderedComponent<Emails> page = Render<Emails>();

        MailTemplates.Show(Template("Büro"), Template("Ablage"));

        page.WaitForAssertion(() => Assert.Equal(["Ablage", "Büro"], CardNames(page)));
        MailTemplates.Show();
        page.WaitForAssertion(() => Assert.Empty(CardNames(page)));
    }

    [Fact]
    public void NothingCanBeCreatedBeforeTheServerHasAnswered()
    {
        MailTemplates.IsConnected = false;

        IRenderedComponent<Emails> page = Render<Emails>();

        AssertDisabled(page, Create, true);
        Assert.DoesNotContain(Empty, PageText(page), StringComparison.Ordinal);
    }

    [Fact]
    public void UnreadableTemplatesAreReportedAndNothingCanBeCreated()
    {
        MailTemplates.Current.OnNext(new MailTemplateList([], false));

        IRenderedComponent<Emails> page = Render<Emails>();

        AssertText(page, Unreadable);
        AssertDisabled(page, Create, true);
        Assert.DoesNotContain(Empty, PageText(page), StringComparison.Ordinal);
    }

    [Fact]
    public void AtMostHundredTemplatesCanBeCreated()
    {
        MailTemplate[] templates = [.. Enumerable.Range(1, 100).Select(number => Template($"Vorlage {number}"))];
        MailTemplates.Show(templates);
        IRenderedComponent<Emails> page = Render<Emails>();

        AssertDisabled(page, Create, true);

        MailTemplates.Show(templates[1..]);
        AssertDisabled(page, Create, false);
    }

    [Fact]
    public async Task DeletingAsksFirst()
    {
        MailTemplate template = Template("Büro");
        MailTemplates.Show(template, Template("Ablage"));
        IRenderedComponent<Emails> page = Render<Emails>();

        await ClickLabelled(page, "Büro löschen");
        page.WaitForAssertion(() => Assert.Contains("„Büro“", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        await Button(page.Find(Dialog), "Abbrechen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        Assert.Empty(MailTemplates.Deleted);

        await ClickLabelled(page, "Büro löschen");
        page.WaitForAssertion(() => page.Find(Dialog));
        await Button(page.Find(Dialog), "Löschen").ClickAsync();

        Assert.Equal([template.Id], MailTemplates.Deleted);
        page.WaitForAssertion(() => Assert.Equal(["Ablage"], CardNames(page)));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
    }

    [Fact]
    public async Task FailedDeletionIsReported()
    {
        MailTemplates.Show(Template("Büro"));
        MailTemplates.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<Emails> page = Render<Emails>();
        await ClickLabelled(page, "Büro löschen");
        page.WaitForAssertion(() => page.Find(Dialog));

        ErrorMessage error = await ReportedError(() => Button(page.Find(Dialog), "Löschen").ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal(["Büro"], CardNames(page));
    }

    [Fact]
    public async Task LeavingThePageDiscardsTheInput()
    {
        MailTemplates.Show(Template("Büro"));
        IRenderedComponent<Emails> page = Render<Emails>();
        await ClickLabelled(page, "Büro bearbeiten");
        await Input(page, "Name", "Anders");

        IRenderedComponent<Emails> reopened = Render<Emails>();

        Assert.Equal(["Büro"], CardNames(reopened));
        await ClickLabelled(reopened, "Büro bearbeiten");
        reopened.WaitForAssertion(() => Assert.Equal("Büro", Value(Control(reopened, "Name"))));
    }

    // Every card has one button to use its template.
    private static string[] CardNames(IRenderedComponent<Emails> page)
        => [.. page.FindAll("button[aria-label$=' verwenden']").Select(button => button.GetAttribute("aria-label")![..^" verwenden".Length])];
}
