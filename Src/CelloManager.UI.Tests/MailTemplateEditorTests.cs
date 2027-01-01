// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MailTemplateEditorTests : MailTemplateTestContext
{
    private const string Save = "Speichern";
    private const string Preview = "Vorschau";
    private const string Cancel = "Abbrechen";
    private const string Line = "Zeile je Position";
    private const string StillUsed = "steht noch in";
    private const string Duplicate = "Den Platzhalter gibt es schon.";

    private static readonly MailTemplate Full = Template("Büro") with
    {
        Subject = "Bestellung {{ stelle }}",
        Fields =
        [
            NewField("Kostenstelle", "stelle", isRequired: true, defaultValue: "4711"),
            NewField("Hinweis", "hinweis", MailFieldKind.MultilineText, defaultValue: "eins\nzwei"),
            NewField("Anzahl", "anzahl", MailFieldKind.Number, defaultValue: "2.5"),
            NewField("Standort", "standort", MailFieldKind.Choice, true, "Süd", "Nord", "Süd"),
            NewField("Termin", "termin", MailFieldKind.Date, defaultValue: MailField.Today),
            NewField("Express", "express", MailFieldKind.YesNo, defaultValue: MailField.Yes),
        ],
    };

    [Fact]
    public async Task NewTemplateStartsWithTheExampleAndNeedsAName()
    {
        IRenderedComponent<Emails> page = await OpenNew();

        Assert.Equal("", Value(Control(page, "Name")));
        Assert.Equal("", Value(Control(page, "Empfänger")));
        Assert.Equal("Bestellung", Value(Control(page, "Betreff")));
        Assert.Equal(["Produkt", "Menge"], Controls(page, "Bezeichnung").Select(Value));
        Assert.Equal(["produkt", "menge"], Controls(page, "Platzhalter").Select(Value));
        Assert.Equal("{{ menge }} x {{ produkt }}", Value(Control(page, Line)));
        Assert.Equal("Guten Tag,\n\nbitte liefern Sie:\n{{ positionen }}\n\nMit freundlichen Grüßen", Value(Control(page, "Text")));
        AssertDisabled(page, Save, true);
        AssertDisabled(page, Preview, true);

        await Input(page, "Name", " Büro ");
        await Click(page, Save);

        MailTemplate saved = Assert.Single(MailTemplates.Saved);
        Assert.Equal(MailTemplate.CreateExample() with { Id = saved.Id, Name = "Büro" }, saved);
        page.WaitForAssertion(() => Assert.NotNull(Labelled(page, "Büro verwenden")));
        Assert.Empty(Controls(page, "Name"));
    }

    [Fact]
    public async Task UnchangedTemplateIsSavedAsItWas()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Full);

        await Click(page, Save);

        Assert.Equal(Full, Assert.Single(MailTemplates.Saved));
    }

    [Fact]
    public async Task EveryInputIsSaved()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Alt"));
        await Input(page, "Name", "Neu");
        await Input(page, "Empfänger", " neu@example.com ");
        await Input(page, "Betreff", "Betreff {{ ort }}");
        await Click(page, "Feld hinzufügen", 0);
        await Input(page, "Bezeichnung", "Ort");
        await Switch(page, "Pflicht", true);
        await Input(page, "Vorgabe", "Köln");
        await Input(page, Line, "{{ produkt }}");
        await Input(page, "Text", "{{ positionen }}\nEnde");

        await Click(page, Save);

        MailTemplate saved = Assert.Single(MailTemplates.Saved);
        Assert.Equal(("Neu", "neu@example.com", "Betreff {{ ort }}", "{{ produkt }}", "{{ positionen }}\nEnde"), (saved.Name, saved.Recipient, saved.Subject, saved.PositionLine, saved.Text));
        Assert.Equal(NewField("Ort", "ort", isRequired: true, defaultValue: "Köln"), Assert.Single(saved.Fields));
    }

    [Theory]
    [InlineData("Name", "", "Bitte einen Namen eingeben.")]
    [InlineData("Empfänger", "kein-empfaenger", "Bitte genau eine E-Mail-Adresse eingeben oder das Feld leer lassen.")]
    [InlineData("Empfänger", "a@example.com; b@example.com", "Bitte genau eine E-Mail-Adresse eingeben oder das Feld leer lassen.")]
    [InlineData("Betreff", " ", "Bitte einen Betreff eingeben.")]
    [InlineData("Zeile je Position", "", "Bitte die Zeile je Position eingeben.")]
    [InlineData("Text", "", "Bitte einen Text eingeben.")]
    [InlineData("Text", "ohne Liste", "Der Text muss „positionen“ oder „positionsliste“ als Platzhalter enthalten.")]
    [InlineData("Bezeichnung", "", "Bitte eine Bezeichnung eingeben.")]
    [InlineData("Platzhalter", "Groß", "Erlaubt sind Kleinbuchstaben von a bis z")]
    [InlineData("Platzhalter", "positionen", "hat in den Texten schon eine andere Bedeutung")]
    [InlineData("Platzhalter", "menge", Duplicate)]
    public async Task InvalidInputIsExplainedAndCannotBeSaved(string label, string invalid, string message)
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        string valid = Value(Controls(page, label)[0]);

        await Input(page, label, invalid);

        AssertDisabled(page, Save, true);
        AssertDisabled(page, Preview, true);
        page.WaitForAssertion(() => Assert.Equal("true", Controls(page, label)[0].GetAttribute("aria-invalid")));
        AssertText(page, message);

        await Input(page, label, valid);
        AssertDisabled(page, Save, false);
        page.WaitForAssertion(() => Assert.DoesNotContain(message, PageText(page), StringComparison.Ordinal));
    }

    [Fact]
    public async Task PlaceholderFollowsTheLabelUntilItIsChanged()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Click(page, "Feld hinzufügen", 0);

        await Input(page, "Bezeichnung", "Liefer");
        await Input(page, "Bezeichnung", "Liefer-Adresse für Öl");
        page.WaitForAssertion(() => Assert.Equal("liefer_adresse_fuer_oel", Value(Controls(page, "Platzhalter")[0])));

        await Input(page, "Platzhalter", "adresse");
        await Input(page, "Bezeichnung", "Anschrift");
        page.WaitForAssertion(() => Assert.Equal("Anschrift", Value(Controls(page, "Bezeichnung")[0])));
        Assert.Equal("adresse", Value(Controls(page, "Platzhalter")[0]));
    }

    /// <summary>The texts already use the placeholder of an existing field.</summary>
    [Fact]
    public async Task ChangingTheLabelOfAnExistingFieldKeepsItsPlaceholder()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));

        await Input(page, "Bezeichnung", "Artikel");
        await Leave(page, "Bezeichnung");

        Assert.Equal("produkt", Value(Controls(page, "Platzhalter")[0]));
        Assert.Equal("{{ menge }} x {{ produkt }}", Value(Control(page, Line)));
    }

    [Fact]
    public async Task ChangedPlaceholderIsRenamedInTheTexts()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro") with
        {
            Subject = "{{ stelle }} {{ menge }}",
            Fields = [NewField("Kostenstelle", "stelle")],
            PositionLine = "{{ stelle }} {{ menge }}",
            Text = "{{ stelle }} {{ positionen }}{{ for p in positionsliste }}{{ p.menge }}{{ end }}",
        });

        await Input(page, "Platzhalter", "kst", 0);
        await Leave(page, "Platzhalter", 0);
        await Input(page, "Platzhalter", "anzahl", 2);
        await Leave(page, "Platzhalter", 2);

        page.WaitForAssertion(() => Assert.Equal("{{ kst }} {{ anzahl }}", Value(Control(page, Line))));
        // The subject cannot use the fields of a position.
        Assert.Equal("{{ kst }} {{ menge }}", Value(Control(page, "Betreff")));
        Assert.Equal("{{ kst }} {{ positionen }}{{ for p in positionsliste }}{{ p.anzahl }}{{ end }}", Value(Control(page, "Text")));
    }

    /// <summary>An unfinished name may be invalid or belong to another field for a moment.</summary>
    [Fact]
    public async Task TextsFollowOnlyAFinishedAndValidPlaceholder()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));

        foreach(string unfinished in (string[])["", "P", "menge"])
        {
            await Input(page, "Platzhalter", unfinished);
            await Leave(page, "Platzhalter");
            Assert.Equal("{{ menge }} x {{ produkt }}", Value(Control(page, Line)));
        }

        await Input(page, "Platzhalter", "artikel");
        Assert.Equal("{{ menge }} x {{ produkt }}", Value(Control(page, Line)));
        await Leave(page, "Platzhalter");

        page.WaitForAssertion(() => Assert.Equal("{{ menge }} x {{ artikel }}", Value(Control(page, Line))));
    }

    [Fact]
    public async Task PlaceholdersCanBeExchanged()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));

        await Input(page, "Platzhalter", "menge", 0);
        await Leave(page, "Platzhalter", 0);
        await Input(page, "Platzhalter", "produkt", 1);
        await Leave(page, "Platzhalter", 1);

        page.WaitForAssertion(() => Assert.Equal("{{ produkt }} x {{ menge }}", Value(Control(page, Line))));
    }

    /// <summary>A new field took the name while the other field had none, and both get valid names at the same moment.</summary>
    [Fact]
    public async Task TwoFieldsWithTheSameFormerPlaceholderCanBeRenamed()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro") with { Subject = "{{ x }}", Fields = [NewField("Stelle", "x")] });
        await Rename(0, "");
        await Click(page, "Feld hinzufügen", 1);
        await Rename(3, "x");
        await Rename(3, "q");
        await Rename(0, "q");

        // Only now both are unique.
        await Input(page, "Platzhalter", "r", 0);
        await Leave(page, "Platzhalter", 0);

        page.WaitForAssertion(() => Assert.Equal("{{ r }}", Value(Control(page, "Betreff"))));

        async Task Rename(int index, string placeholder)
        {
            await Input(page, "Platzhalter", placeholder, index);
            if(placeholder != "q")
            {
                await Leave(page, "Platzhalter", index);
            }
        }
    }

    [Fact]
    public async Task PlaceholderThatFollowsTheLabelIsRenamedToo()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Click(page, "Feld hinzufügen", 0);
        await Input(page, "Bezeichnung", "Ort");
        await Leave(page, "Bezeichnung");
        await Input(page, "Betreff", "{{ ort }}");

        await Input(page, "Bezeichnung", "Stadt");
        await Leave(page, "Bezeichnung");

        page.WaitForAssertion(() => Assert.Equal("{{ stadt }}", Value(Control(page, "Betreff"))));
    }

    /// <summary>Saving with the keyboard does not leave the field.</summary>
    [Fact]
    public async Task SavingRenamesAnUnfinishedPlaceholderToo()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Input(page, "Platzhalter", "artikel");

        await Click(page, Save);

        Assert.Equal("{{ menge }} x {{ artikel }}", Assert.Single(MailTemplates.Saved).PositionLine);
    }

    [Fact]
    public async Task RemovedFieldIsReportedWhileATextUsesIt()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro") with
        {
            Subject = "{{ stelle }}",
            Fields = [NewField("Kostenstelle", "stelle"), NewField("Hinweis", "hinweis")],
            PositionLine = "{{ menge }} {{ stelle }}",
        });

        await ClickLabelled(page, "Feld „Hinweis“ entfernen");
        await ClickLabelled(page, "Feld „Produkt“ entfernen");
        page.WaitForAssertion(() => Assert.Equal(2, Controls(page, "Bezeichnung").Length));
        Assert.DoesNotContain(StillUsed, PageText(page), StringComparison.Ordinal);

        await ClickLabelled(page, "Feld „Kostenstelle“ entfernen");
        AssertText(page, "„Kostenstelle“ ist entfernt, aber {{ stelle }} steht noch in: Betreff, Zeile je Position.");
        await Input(page, "Betreff", "Bestellung");
        AssertText(page, "„Kostenstelle“ ist entfernt, aber {{ stelle }} steht noch in: Zeile je Position.");
        await Input(page, Line, "{{ menge }}");
        page.WaitForAssertion(() => Assert.DoesNotContain(StillUsed, PageText(page), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReplacedFieldIsNotReported()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await ClickLabelled(page, "Feld „Produkt“ entfernen");
        AssertText(page, "„Produkt“ ist entfernt, aber {{ produkt }} steht noch in: Zeile je Position.");

        await Click(page, "Feld hinzufügen", 1);
        await Input(page, "Bezeichnung", "Produkt", 1);

        page.WaitForAssertion(() => Assert.DoesNotContain(StillUsed, PageText(page), StringComparison.Ordinal));
    }

    [Fact]
    public async Task LastRemovedPositionFieldIsReportedWithTheListOfPositions()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));

        await ClickLabelled(page, "Feld „Produkt“ entfernen");
        await ClickLabelled(page, "Feld „Menge“ entfernen");

        AssertText(page, "Ohne Felder je Position gibt es keine Positionen, aber {{ positionen }} steht noch in: Text.");
        Assert.DoesNotContain("ist entfernt", PageText(page), StringComparison.Ordinal);
        await Input(page, "Text", "Bitte um Rückruf");
        page.WaitForAssertion(() => Assert.DoesNotContain(StillUsed, PageText(page), StringComparison.Ordinal));
    }

    [Fact]
    public async Task RemovedFieldIsReportedWithItsNewPlaceholder()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Input(page, "Platzhalter", "artikel");
        await Leave(page, "Platzhalter");

        await ClickLabelled(page, "Feld „Produkt“ entfernen");

        AssertText(page, "„Produkt“ ist entfernt, aber {{ artikel }} steht noch in: Zeile je Position.");
    }

    private static Task Leave(IRenderedComponent<Emails> page, string label, int index = 0) => Controls(page, label)[index].BlurAsync(new());

    [Fact]
    public async Task FieldsCanBeMovedAndRemoved()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Full);
        Assert.True(Labelled(page, "Feld „Kostenstelle“ nach oben").HasAttribute("disabled"));
        Assert.True(Labelled(page, "Feld „Express“ nach unten").HasAttribute("disabled"));
        Assert.True(Labelled(page, "Feld „Produkt“ nach oben").HasAttribute("disabled"));

        await ClickLabelled(page, "Feld „Kostenstelle“ nach unten");
        await ClickLabelled(page, "Feld „Express“ nach oben");
        await ClickLabelled(page, "Feld „Anzahl“ entfernen");
        await ClickLabelled(page, "Feld „Menge“ nach oben");

        page.WaitForAssertion(() => Assert.Equal(["Hinweis", "Kostenstelle", "Standort", "Express", "Termin", "Menge", "Produkt"], Controls(page, "Bezeichnung").Select(Value)));
        await Click(page, Save);
        MailTemplate saved = Assert.Single(MailTemplates.Saved);
        Assert.Equal([Full.Fields[1], Full.Fields[0], Full.Fields[3], Full.Fields[5], Full.Fields[4]], saved.Fields);
        Assert.Equal([Full.PositionFields[1], Full.PositionFields[0]], saved.PositionFields);
    }

    [Fact]
    public async Task NumberOfFieldsIsLimited()
    {
        MailTemplate template = Template("Büro") with
        {
            Fields = [.. Enumerable.Range(1, 19).Select(number => NewField("Feld", $"a{number}"))],
            PositionFields = [.. Enumerable.Range(1, 9).Select(number => NewField("Feld", $"b{number}"))],
        };
        IRenderedComponent<Emails> page = await OpenEditor(template);

        await Click(page, "Feld hinzufügen", 0);
        await Click(page, "Feld hinzufügen", 1);

        page.WaitForAssertion(() => Assert.All(AddButtons(page), button => Assert.True(button.HasAttribute("disabled"))));
        Assert.Equal(30, Controls(page, "Bezeichnung").Length);
    }

    [Fact]
    public async Task WithoutPositionFieldsThereIsNoLine()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));

        await ClickLabelled(page, "Feld „Produkt“ entfernen");
        await ClickLabelled(page, "Feld „Menge“ entfernen");
        page.WaitForAssertion(() => Assert.Empty(Controls(page, Line)));
        await Input(page, "Text", "Bitte um Rückruf");
        await Click(page, Save);

        MailTemplate saved = Assert.Single(MailTemplates.Saved);
        Assert.Empty(saved.PositionFields);
        Assert.Equal("", saved.PositionLine);
    }

    [Theory]
    [InlineData("Mehrzeiliger Text", MailFieldKind.MultilineText)]
    [InlineData("Zahl", MailFieldKind.Number)]
    [InlineData("Datum", MailFieldKind.Date)]
    [InlineData("Ja/Nein", MailFieldKind.YesNo)]
    public async Task ChangedKindDropsThePreviousDefault(string name, MailFieldKind kind)
    {
        MailTemplate template = Template("Büro") with { Fields = [NewField("Ort", "ort", isRequired: true, defaultValue: "Köln")] };
        IRenderedComponent<Emails> page = await OpenEditor(template);

        await Select(page, "Art", name);
        await Click(page, Save);

        // "Ja/Nein" always has a value.
        Assert.Equal(NewField("Ort", "ort", kind, kind != MailFieldKind.YesNo), Assert.Single(Assert.Single(MailTemplates.Saved).Fields));
    }

    [Fact]
    public async Task ChoiceNeedsEntriesAndItsDefaultIsOneOfThem()
    {
        MailTemplate template = Template("Büro") with { Fields = [NewField("Ort", "ort")] };
        IRenderedComponent<Emails> page = await OpenEditor(template);
        await Select(page, "Art", "Auswahl");
        AssertText(page, "Bitte mindestens einen Eintrag eingeben.");
        AssertDisabled(page, Save, true);

        await Input(page, "Einträge", "Nord\nNord");
        AssertText(page, "Jeder Eintrag darf nur einmal vorkommen.");
        await Input(page, "Einträge", "Nord\n\n Süd \n");
        await Select(page, "Vorgabe", "Süd");
        AssertDisabled(page, Save, false);

        await Input(page, "Einträge", "Nord\nWest");
        AssertText(page, "Die Vorgabe muss einer der Einträge sein.");
        AssertDisabled(page, Save, true);

        await Input(page, "Einträge", "Nord\n\n Süd \n");
        await Click(page, Save);
        Assert.Equal(NewField("Ort", "ort", MailFieldKind.Choice, false, "Süd", "Nord", "Süd"), Assert.Single(Assert.Single(MailTemplates.Saved).Fields));
    }

    [Fact]
    public async Task DefaultsOfTheOtherKindsCanBeChanged()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Full);

        await Input(page, "Vorgabe", "3.25", 2);
        await Switch(page, "Vorgabe: heute", false);
        await Switch(page, "Vorgabe: Ja", false);
        await Click(page, Save);

        Assert.Equal(["4711", "eins\nzwei", "3.25", "Süd", "", ""], Assert.Single(MailTemplates.Saved).Fields.Select(field => field.DefaultValue));
    }

    [Fact]
    public async Task InvalidDefaultCannotBeSaved()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Full);

        await Input(page, "Vorgabe", "1000000", 2);

        AssertDisabled(page, Save, true);
        AssertText(page, "Erlaubt sind Zahlen von 0 bis 999.999 mit höchstens zwei Nachkommastellen.");
    }

    [Fact]
    public async Task YesNoCannotBeRequired()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro") with { Fields = [NewField("Express", "express", MailFieldKind.YesNo)], PositionFields = [], PositionLine = "", Text = "x" });

        Assert.DoesNotContain("Pflicht", page.FindAll("label").Select(label => label.TextContent.Trim()));
    }

    [Fact]
    public async Task PreviewShowsTheUnsavedTemplate()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Input(page, "Betreff", "Neu");

        await Click(page, Preview);

        page.WaitForAssertion(() => Assert.Equal(["Betreff der Vorschau", "Text der Vorschau\nZeile 2"], page.Find(Dialog).QuerySelectorAll("input, textarea").Select(Value)));
        Assert.Equal("Neu", Assert.Single(MailTemplates.Previewed).Subject);
        Assert.Empty(MailTemplates.Saved);
        await Button(page.Find(Dialog), "Schließen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        Assert.Equal("Neu", Value(Control(page, "Betreff")));
    }

    [Theory]
    [InlineData(Save)]
    [InlineData(Preview)]
    public async Task RejectionIsShownAndKeepsTheInput(string button)
    {
        const string reason = "Text, Zeile 3, Spalte 5: unbekannt";
        MailTemplates.Rejection = new ErrorMessage("E-Mail-Vorlagen", reason);
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Input(page, "Betreff", "Neu");

        await Click(page, button);

        AssertText(page, reason);
        Assert.Equal("Neu", Value(Control(page, "Betreff")));
        Assert.Empty(page.FindAll(Dialog));
        MailTemplates.Rejection = null;
        await Click(page, Save);
        Assert.Equal("Neu", Assert.Single(MailTemplates.Saved).Subject);
    }

    [Theory]
    [InlineData(Save)]
    [InlineData(Preview)]
    public async Task FailedRequestIsReportedAndCanBeRepeated(string button)
    {
        MailTemplates.RequestError = new HttpRequestException("Server nicht erreichbar");
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Input(page, "Betreff", "Neu");

        ErrorMessage error = await ReportedError(() => Click(page, button));

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Equal("Neu", Value(Control(page, "Betreff")));
        AssertDisabled(page, button, false);
    }

    [Fact]
    public async Task CancelWithoutChangesReturnsToTheCards()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Full);
        await Input(page, "Name", "Anders");
        await Input(page, "Name", Full.Name);

        await Click(page, Cancel);

        page.WaitForAssertion(() => Assert.NotNull(Labelled(page, "Büro verwenden")));
        Assert.Empty(page.FindAll(Dialog));
    }

    [Fact]
    public async Task CancelAsksBeforeDiscardingChanges()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await Input(page, "Bezeichnung", "");

        await Click(page, Cancel);
        page.WaitForAssertion(() => page.Find(Dialog));
        await Button(page.Find(Dialog), "Weiter bearbeiten").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
        Assert.Equal("", Value(Controls(page, "Bezeichnung")[0]));

        await Click(page, Cancel);
        page.WaitForAssertion(() => page.Find(Dialog));
        await Button(page.Find(Dialog), "Verwerfen").ClickAsync();

        page.WaitForAssertion(() => Assert.NotNull(Labelled(page, "Büro verwenden")));
        Assert.Empty(MailTemplates.Saved);
    }

    [Fact]
    public async Task ChangesOfOtherBrowsersKeepTheInput()
    {
        MailTemplate template = Template("Büro");
        IRenderedComponent<Emails> page = await OpenEditor(template);
        await Input(page, "Betreff", "Mein Betreff");

        MailTemplates.Show(template with { Subject = "Anderer Betreff", Text = "{{ positionen }}" });
        MailTemplates.Show();
        await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Mein Betreff", Value(Control(page, "Betreff")));
        await Click(page, Save);
        Assert.Equal(template with { Subject = "Mein Betreff" }, Assert.Single(MailTemplates.Saved));
    }

    [Theory]
    [InlineData("Betreff", new[] { "{{ datum }}", "{{ stelle }}" })]
    [InlineData(Line, new[] { "{{ datum }}", "{{ stelle }}", "{{ produkt }}", "{{ menge }}" })]
    [InlineData("Text", new[] { "{{ datum }}", "{{ stelle }}", "{{ positionen }}", "{{ positionsliste }}" })]
    public async Task HelpNamesThePlaceholdersOfTheTemplateForEachText(string text, string[] placeholders)
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro") with { Fields = [NewField("Kostenstelle", "stelle")] });

        await OpenHelp(page, text);

        Assert.Contains($"Platzhalter in „{text}“", page.Find(Dialog).TextContent, StringComparison.Ordinal);
        Assert.Equal(placeholders, HelpRows(page));
        Assert.Contains("Feld „Kostenstelle“", page.Find(Dialog).TextContent, StringComparison.Ordinal);
        Assert.Contains("{{ if express == \"Ja\" }}", page.Find(Dialog).TextContent, StringComparison.Ordinal);
        Assert.Contains("{{ if hinweis != \"\" }}", page.Find(Dialog).TextContent, StringComparison.Ordinal);
        await Button(page.Find(Dialog), "Schließen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
    }

    [Theory]
    [InlineData("Betreff")]
    [InlineData(Line)]
    [InlineData("Text")]
    public async Task HelpLinksToTheDocumentationInANewTab(string text)
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));

        await OpenHelp(page, text);

        AngleSharp.Dom.IElement link = Assert.Single(page.Find(Dialog).QuerySelectorAll("a"), link => link.TextContent.Contains("Scriban-Dokumentation", StringComparison.Ordinal));
        Assert.Equal("https://scriban.github.io/docs/language/", link.GetAttribute("href"));
        Assert.Equal("_blank", link.GetAttribute("target"));
    }

    [Fact]
    public async Task HelpFollowsTheUnsavedFields()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro"));
        await ClickLabelled(page, "Feld „Menge“ entfernen");
        await Input(page, "Platzhalter", "reiniger");

        await OpenHelp(page, Line);
        Assert.Equal(["{{ datum }}", "{{ reiniger }}"], HelpRows(page));
        await Button(page.Find(Dialog), "Schließen").ClickAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));

        await OpenHelp(page, "Text");
        Assert.Contains("{{ for position in positionsliste }}{{ position.reiniger }}", page.Find(Dialog).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HelpOmitsWhatTheTemplateCannotUse()
    {
        IRenderedComponent<Emails> page = await OpenEditor(Template("Büro") with { Fields = [NewField("Ort", "ort")], PositionFields = [], PositionLine = "", Text = "x" });
        await Input(page, "Platzhalter", "Ungültig");

        await OpenHelp(page, "Text");

        Assert.Equal(["{{ datum }}"], HelpRows(page));
        Assert.DoesNotContain("positionsliste", page.Find(Dialog).TextContent, StringComparison.Ordinal);
    }

    private static async Task OpenHelp(IRenderedComponent<Emails> page, string text)
    {
        await ClickLabelled(page, $"Hilfe zu „{text}“");
        page.WaitForAssertion(() => page.Find(Dialog));
    }

    private static IEnumerable<string> HelpRows(IRenderedComponent<Emails> page)
        => page.Find(Dialog).QuerySelectorAll("tbody tr").Select(row => row.QuerySelector("td")!.TextContent.Trim());

    private async Task<IRenderedComponent<Emails>> OpenNew()
    {
        IRenderedComponent<Emails> page = Render<Emails>();
        await Click(page, "Neue Vorlage");
        page.WaitForAssertion(() => Assert.NotNull(Control(page, "Name")));
        return page;
    }

    private async Task<IRenderedComponent<Emails>> OpenEditor(MailTemplate template)
    {
        MailTemplates.Show(template);
        IRenderedComponent<Emails> page = Render<Emails>();
        await ClickLabelled(page, $"{template.Name} bearbeiten");
        page.WaitForAssertion(() => Assert.NotNull(Control(page, "Name")));
        return page;
    }

    private static IElement[] AddButtons(IRenderedComponent<Emails> page) => [.. page.FindAll("button").Where(button => button.TextContent.Trim() == "Feld hinzufügen")];

    // The buttons of the general fields and of the fields for each position have the same text.
    private static async Task Click(IRenderedComponent<Emails> page, string text, int index)
    {
        Assert.Equal("Feld hinzufügen", text);
        int before = Controls(page, "Bezeichnung").Length;
        await AddButtons(page)[index].ClickAsync();
        page.WaitForAssertion(() => Assert.Equal(before + 1, Controls(page, "Bezeichnung").Length));
    }
}
