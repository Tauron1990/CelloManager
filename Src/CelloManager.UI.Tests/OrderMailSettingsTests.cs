// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class OrderMailSettingsTests : EditorTestContext
{
    private const string Recipient = "Empfänger";
    private const string Subject = "Betreff";
    private const string Salutation = "Anrede";
    private const string Template = "Textvorlage";
    private const string OpenOnOrder = "E-Mail direkt beim Bestellen öffnen";
    private const string SavedMessage = "Die E-Mail-Einstellungen wurden gespeichert.";

    [Fact]
    public void ShowsTheCurrentSettingsAndTheVariables()
    {
        Mails.Current.OnNext(new OrderMailSettings("a@example.com", "Folien", "Hallo", "Zeile {{ gesamt }}", true));

        IRenderedComponent<Options> page = OpenPage();

        Assert.Equal(["a@example.com", "Folien", "Hallo", "Zeile {{ gesamt }}"], Values(page));
        Assert.True(Control(page, OpenOnOrder).HasAttribute("checked"));
        string text = Panel(page).TextContent;
        Assert.All(["anrede", "datum", "gesamt", "kategorien", "folien", "name", "menge"], name => Assert.Contains(name, text, StringComparison.Ordinal));
    }

    [Fact]
    public void LinksToTheDocumentationInANewTab()
    {
        IRenderedComponent<Options> page = OpenPage();

        IElement link = Assert.Single(Panel(page).QuerySelectorAll("a"), link => link.TextContent.Contains("Scriban-Dokumentation", StringComparison.Ordinal));
        Assert.Equal("https://scriban.github.io/docs/language/", link.GetAttribute("href"));
        Assert.Equal("_blank", link.GetAttribute("target"));
    }

    [Fact]
    public async Task SavesTheInput()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Control(page, Recipient).InputAsync(" b@example.com ");
        await Control(page, Subject).InputAsync("Neu");
        await Control(page, Salutation).InputAsync("");
        await Control(page, Template).InputAsync("{{ datum }}");
        await Control(page, OpenOnOrder).ChangeAsync(true);

        await SaveButton(page).ClickAsync();

        Assert.Equal(new OrderMailSettings("b@example.com", "Neu", "", "{{ datum }}", true), Assert.Single(Mails.Saved));
        page.WaitForAssertion(() => Assert.Contains(SavedMessage, Panel(page).TextContent, StringComparison.Ordinal));
        Assert.Equal(["b@example.com", "Neu", "", "{{ datum }}"], Values(page));
    }

    [Theory]
    [InlineData(Recipient, "ohne-at", "x@example.com")]
    [InlineData(Recipient, "a@example.com, b@example.com", "")]
    [InlineData(Subject, "", "x")]
    [InlineData(Subject, "LONG201", "x")]
    [InlineData(Salutation, "LONG201", "")]
    [InlineData(Template, " ", "x")]
    [InlineData(Template, "LONG10001", "x")]
    public async Task InvalidInputCannotBeSaved(string field, string invalid, string valid)
    {
        IRenderedComponent<Options> page = OpenPage();

        await Control(page, field).InputAsync(invalid.StartsWith("LONG", StringComparison.Ordinal) ? new string('x', int.Parse(invalid[4..])) : invalid);
        page.WaitForAssertion(() =>
                              {
                                  Assert.True(SaveButton(page).HasAttribute("disabled"));
                                  Assert.Equal("true", Control(page, field).GetAttribute("aria-invalid"));
                              });

        await Control(page, field).InputAsync(valid);
        page.WaitForAssertion(() => Assert.False(SaveButton(page).HasAttribute("disabled")));
    }

    [Fact]
    public async Task RejectionIsShownAndKeepsTheInput()
    {
        Mails.Rejection = new ErrorMessage("Vorlage", "Zeile 1, Spalte 4: Fehler");
        IRenderedComponent<Options> page = OpenPage();
        await Control(page, Template).InputAsync("{{ falsch }}");

        await SaveButton(page).ClickAsync();

        page.WaitForAssertion(() => Assert.Contains("Zeile 1, Spalte 4: Fehler", Panel(page).TextContent, StringComparison.Ordinal));
        Assert.DoesNotContain(SavedMessage, Panel(page).TextContent, StringComparison.Ordinal);
        Assert.Equal("{{ falsch }}", Value(Control(page, Template)));

        Mails.Rejection = null;
        await SaveButton(page).ClickAsync();
        page.WaitForAssertion(() => Assert.DoesNotContain("Spalte 4", Panel(page).TextContent, StringComparison.Ordinal));
        Assert.Single(Mails.Saved);
    }

    [Fact]
    public async Task FailedRequestIsReportedAndCanBeRepeated()
    {
        IRenderedComponent<Options> page = OpenPage();
        await Control(page, Subject).InputAsync("Neu");
        Mails.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => SaveButton(page).ClickAsync());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Mails.RequestError = null;
        page.WaitForAssertion(() => Assert.False(SaveButton(page).HasAttribute("disabled")));
        await SaveButton(page).ClickAsync();
        Assert.Equal("Neu", Assert.Single(Mails.Saved).Subject);
    }

    [Fact]
    public async Task ChangesFromOtherClientsAppearUnlessThereIsUnsavedInput()
    {
        IRenderedComponent<Options> page = OpenPage();

        Mails.Current.OnNext(OrderMailSettings.Default with { Subject = "Von anderen" });
        page.WaitForAssertion(() => Assert.Equal("Von anderen", Value(Control(page, Subject))));

        await Control(page, Salutation).InputAsync("Meine Anrede");
        Mails.Current.OnNext(OrderMailSettings.Default with { Subject = "Noch einmal" });
        page.WaitForAssertion(() => Assert.Equal("Meine Anrede", Value(Control(page, Salutation))));
        Assert.Equal("Von anderen", Value(Control(page, Subject)));

        await SaveButton(page).ClickAsync();
        Assert.Equal(("Von anderen", "Meine Anrede"), (Mails.Saved.Single().Subject, Mails.Saved.Single().Salutation));

        Mails.Current.OnNext(OrderMailSettings.Default with { Subject = "Danach" });
        page.WaitForAssertion(() => Assert.Equal("Danach", Value(Control(page, Subject))));
    }

    private IRenderedComponent<Options> OpenPage() => Render<Options>(parameters => parameters.Add(options => options.Tab, "cellomanager"));

    /// <summary>The frame of the order mail; other frames of the tab may have buttons with the same name.</summary>
    private static IElement Panel(IRenderedComponent<Options> page)
        => Assert.Single(
            page.Find($"[role=tabpanel][aria-labelledby='{page.FindAll("[role=tab]").Single(tab => tab.TextContent.Trim() == "Cello Manager").Id}']").Children,
            frame => frame.TextContent.Contains("Bestell-E-Mail", StringComparison.Ordinal));

    private static IElement SaveButton(IRenderedComponent<Options> page) => Button(Panel(page), "Speichern");

    private static string?[] Values(IRenderedComponent<Options> page)
        => [.. new[] { Recipient, Subject, Salutation, Template }.Select(label => Value(Control(page, label)))];

    private static string? Value(IElement control) => control.GetAttribute("value") ?? control.TextContent;

    /// <summary>Finds the control of a label that either refers to it or contains it.</summary>
    private static IElement Control(IRenderedComponent<Options> page, string label)
    {
        IElement element = Assert.Single(
            Panel(page).QuerySelectorAll("label"),
            candidate => string.Equals(candidate.TextContent.Trim().TrimEnd('*').Trim(), label, StringComparison.Ordinal));
        return element.GetAttribute("for") is { } id ? page.Find($"[id='{id}']") : element.QuerySelector("input")!;
    }
}
