// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MailFormTests : MailTemplateTestContext
{
    private const string Create = "E-Mail erstellen";
    private const string Add = "Position hinzufügen";
    private const string Close = "Schließen";
    private const string Link = "mailto:a@example.com?subject=Betreff&body=Text";

    private static readonly MailTemplate AllKinds = Template("Büro") with
    {
        Fields =
        [
            NewField("Kostenstelle", "stelle", isRequired: true, defaultValue: "4711"),
            NewField("Hinweis", "hinweis", MailFieldKind.MultilineText, defaultValue: "eins\nzwei"),
            NewField("Anzahl", "anzahl", MailFieldKind.Number, defaultValue: "2.5"),
            NewField("Standort", "standort", MailFieldKind.Choice, true, "Süd", "Nord", "Süd"),
            NewField("Termin", "termin", MailFieldKind.Date, defaultValue: MailField.Today),
            NewField("Express", "express", MailFieldKind.YesNo, defaultValue: MailField.Yes),
            NewField("Abholen", "abholen", MailFieldKind.YesNo),
        ],
        PositionFields = [],
        PositionLine = "",
        Text = "Text",
    };

    [Fact]
    public async Task FormStartsWithTheDefaultsInTheOrderOfTheTemplate()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds with { PositionFields = Template("x").PositionFields });
        string today = DateTime.Now.ToString("yyyy-MM-dd");

        string text = page.Find(Dialog).TextContent;
        int[] places = [.. new[] { "Büro", "Kostenstelle", "Hinweis", "Anzahl", "Standort", "Termin", "Express", "Abholen", "Positionen", "Produkt", "Menge" }.Select(part => text.IndexOf(part, StringComparison.Ordinal))];
        Assert.DoesNotContain(-1, places);
        Assert.Equal(places.Order(), places);

        await Input(page, "Produkt", "Toner");
        await Click(page, Create);

        Assert.Equal(
            [
                Entered("stelle", MailFieldKind.Text, "4711"),
                Entered("hinweis", MailFieldKind.MultilineText, "eins\nzwei"),
                Entered("anzahl", MailFieldKind.Number, "2.5"),
                Entered("standort", MailFieldKind.Choice, "Süd"),
                Entered("termin", MailFieldKind.Date, today),
                Entered("express", MailFieldKind.YesNo, MailField.Yes),
                Entered("abholen", MailFieldKind.YesNo, MailField.No),
            ],
            Assert.Single(MailTemplates.Created).Input.Values);
    }

    [Fact]
    public async Task EveryKindCanBeEntered()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);
        await Input(page, "Kostenstelle", "{{ datum }}");
        await Input(page, "Hinweis", "drei\nvier");
        await Input(page, "Anzahl", "10.25");
        await Select(page, "Standort", "Nord");
        await Input(page, "Termin", "2027-02-03");
        await Switch(page, "Express", false);
        await Switch(page, "Abholen", true);

        await Click(page, Create);

        Assert.Equal(["{{ datum }}", "drei\nvier", "10.25", "Nord", "2027-02-03", "Nein", "Ja"], Assert.Single(MailTemplates.Created).Input.Values.Select(value => value.Value));
        Assert.Equal(AllKinds.Id, MailTemplates.Created[0].TemplateId);
        Assert.Empty(MailTemplates.Created[0].Input.Positions);
    }

    [Theory]
    [InlineData("Hinweis")]
    [InlineData("Anzahl")]
    [InlineData("Termin")]
    public async Task OptionalFieldsMayBeEmpty(string label)
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);

        await Input(page, label, "");
        await Click(page, Create);

        Assert.Equal("", Assert.Single(MailTemplates.Created).Input.Values.Single(value => value.Placeholder == label.ToLowerInvariant()).Value);
    }

    [Fact]
    public async Task OptionalChoiceCanBeCleared()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds with { Fields = [AllKinds.Fields[3] with { IsRequired = false }] });

        await Select(page, "Standort", "Keine Auswahl");
        await Click(page, Create);

        Assert.Equal("", Assert.Single(Assert.Single(MailTemplates.Created).Input.Values).Value);
    }

    [Theory]
    [InlineData("Kostenstelle", "", "Bitte ausfüllen.")]
    [InlineData("Anzahl", "-1", "Erlaubt sind Zahlen von 0 bis 999.999 mit höchstens zwei Nachkommastellen.")]
    [InlineData("Anzahl", "1.255", "Erlaubt sind Zahlen von 0 bis 999.999 mit höchstens zwei Nachkommastellen.")]
    public async Task InvalidInputIsExplainedAndCreatesNoMail(string label, string invalid, string message)
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);

        await Input(page, label, invalid);

        AssertDisabled(page, Create, true);
        AssertText(page, message);
        await Input(page, label, "1");
        AssertDisabled(page, Create, false);
        page.WaitForAssertion(() => Assert.DoesNotContain(message, PageText(page), StringComparison.Ordinal));
    }

    [Fact]
    public async Task TooLongTextIsExplained()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);

        await Input(page, "Kostenstelle", new string('x', 201));
        AssertText(page, "Es sind höchstens 200 Zeichen erlaubt.");
        await Input(page, "Kostenstelle", "x");
        await Input(page, "Hinweis", new string('x', 2001));
        AssertText(page, "Es sind höchstens 2.000 Zeichen erlaubt.");
        AssertDisabled(page, Create, true);
    }

    [Fact]
    public async Task PositionsCanBeAddedAndRemoved()
    {
        IRenderedComponent<Emails> page = await OpenForm(Template("Büro"));
        Assert.True(Labelled(page, "Position 1 entfernen").HasAttribute("disabled"));
        AssertDisabled(page, Create, true);
        await Input(page, "Produkt", "Papier");
        await Click(page, Add);
        AssertDisabled(page, Create, true);
        await Input(page, "Produkt", "Toner", 1);
        await Input(page, "Menge", "2.5", 1);
        await Click(page, Add);
        await Input(page, "Produkt", "Stifte", 2);

        await ClickLabelled(page, "Position 1 entfernen");
        page.WaitForAssertion(() => Assert.Equal(["Toner", "Stifte"], Controls(page, "Produkt").Select(Value)));
        await Click(page, Create);

        Assert.Equal(
            [["Toner", "2.5"], ["Stifte", "1"]],
            Assert.Single(MailTemplates.Created).Input.Positions.Select(position => position.Values.Select(value => value.Value).ToArray()));
        await ClickLabelled(page, "Position 2 entfernen");
        page.WaitForAssertion(() => Assert.True(Labelled(page, "Position 1 entfernen").HasAttribute("disabled")));
    }

    [Fact]
    public async Task AtMostHundredPositionsArePossible()
    {
        IRenderedComponent<Emails> page = await OpenForm(Template("Büro") with { PositionFields = [NewField("Hinweis", "hinweis")] });

        for (int count = 1; count < 100; count++)
        {
            await Click(page, Add);
        }

        page.WaitForAssertion(() => Assert.Equal(100, Controls(page, "Hinweis").Length));
        AssertDisabled(page, Add, true);
        AssertDisabled(page, Create, false);
    }

    [Fact]
    public async Task WithoutPositionFieldsThereAreNoPositions()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);

        Assert.DoesNotContain("Position", page.Find(Dialog).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MailIsOpenedAsOftenAsWantedAndTheFormStaysOpen()
    {
        IRenderedComponent<Emails> page = await OpenForm(Template("Büro"));
        await Input(page, "Produkt", "Toner");

        await Click(page, Create);
        await Click(page, Create);

        page.WaitForAssertion(() => Assert.Equal([Link, Link], OpenedLinks()));
        Assert.Equal("Toner", Value(Control(page, "Produkt")));
        await Click(page, Close);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));

        await ClickLabelled(page, "Büro verwenden");
        page.WaitForAssertion(() => Assert.Equal("", Value(Control(page, "Produkt"))));
    }

    [Fact]
    public async Task LongMailIsShownForCopying()
    {
        MailTemplates.Mail = new OrderMail("a@example.com", "Betreff", "Langer Text\nZeile 2", "mailto:a@example.com?subject=Betreff", false);
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);

        await Click(page, Create);

        IElement? dialog = null;
        page.WaitForAssertion(() => dialog = Assert.Single(page.FindAll(Dialog), candidate => candidate.TextContent.Contains("zu lang", StringComparison.Ordinal)));
        Assert.DoesNotContain("Bestell-E-Mail", dialog!.TextContent, StringComparison.Ordinal);
        Assert.Equal("Langer Text\nZeile 2", Value(Assert.Single(dialog.QuerySelectorAll("textarea"))));
        Assert.Equal("mailto:a@example.com?subject=Betreff", Assert.Single(dialog.QuerySelectorAll("a"), link => link.TextContent.Trim() == "E-Mail ohne Text öffnen").GetAttribute("href"));
        Assert.Empty(OpenedLinks());

        await Button(dialog, Close).ClickAsync();
        page.WaitForAssertion(() => Assert.Single(page.FindAll(Dialog)));
        Assert.Equal("4711", Value(Control(page, "Kostenstelle")));
    }

    [Fact]
    public async Task RejectionIsShownInTheFormAndKeepsTheInput()
    {
        MailTemplates.Rejection = new ErrorMessage("E-Mail", "Bitte das Formular erneut öffnen.");
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);
        await Input(page, "Kostenstelle", "0815");

        await Click(page, Create);

        page.WaitForAssertion(() => Assert.Contains("Bitte das Formular erneut öffnen.", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        Assert.Empty(OpenedLinks());
        Assert.Equal("0815", Value(Control(page, "Kostenstelle")));
        MailTemplates.Rejection = null;
        await Click(page, Create);
        page.WaitForAssertion(() => Assert.DoesNotContain("erneut öffnen", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        page.WaitForAssertion(() => Assert.Equal([Link], OpenedLinks()));
    }

    [Fact]
    public async Task FailedRequestIsReportedAndCanBeRepeated()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);
        MailTemplates.RequestError = new HttpRequestException("Server nicht erreichbar");

        ErrorMessage error = await ReportedError(() => Click(page, Create));

        Assert.Equal("Server nicht erreichbar", error.Message);
        MailTemplates.RequestError = null;
        await Click(page, Create);
        page.WaitForAssertion(() => Assert.Equal([Link], OpenedLinks()));
    }

    [Fact]
    public async Task ChangesOfOtherBrowsersKeepTheForm()
    {
        IRenderedComponent<Emails> page = await OpenForm(AllKinds);
        await Input(page, "Kostenstelle", "0815");

        MailTemplates.Show(AllKinds with { Name = "Anders", Fields = [] });
        MailTemplates.Show();
        await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);

        Assert.Contains("Büro", page.Find(Dialog).TextContent, StringComparison.Ordinal);
        await Click(page, Create);
        Assert.Equal((AllKinds.Id, "0815"), (MailTemplates.Created[0].TemplateId, MailTemplates.Created[0].Input.Values[0].Value));
    }

    private async Task<IRenderedComponent<Emails>> OpenForm(MailTemplate template)
    {
        MailTemplates.Show(template);
        IRenderedComponent<Emails> page = Render<Emails>();
        await ClickLabelled(page, $"{template.Name} verwenden");
        page.WaitForAssertion(() => page.Find(Dialog));
        return page;
    }
}
