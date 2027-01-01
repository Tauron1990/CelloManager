// ReSharper disable All

using System.Collections.Immutable;
using System.Globalization;
using CelloManager.Core.Logic.Mails;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class MailTemplateRendererTests
{
    private static readonly DateOnly Today = new(2027, 1, 5);

    private static readonly MailTemplate Example = MailTemplate.CreateExample() with { Name = "Büromaterial", Recipient = "buero@example.com" };

    [Fact]
    public void ExampleListsThePositions()
    {
        OrderMail mail = Mail(Example, Input(Position(Text("produkt", "Druckerpapier A4"), Number("menge", "10")), Position(Text("produkt", "Toner"), Number("menge", "2.5"))));

        Assert.Equal("Guten Tag,\n\nbitte liefern Sie:\n10 x Druckerpapier A4\n2,5 x Toner\n\nMit freundlichen Grüßen", mail.Body);
        Assert.Equal(("buero@example.com", "Bestellung"), (mail.Recipient, mail.Subject));
        Assert.True(mail.IsBodyInLink);
        Assert.StartsWith("mailto:buero@example.com?subject=Bestellung&body=Guten%20Tag%2C%0D%0A%0D%0A", mail.Link, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MailFieldKind.Text, "  a  b ", "  a  b ")]
    [InlineData(MailFieldKind.MultilineText, "eins\r\nzwei\n\ndrei", "eins\nzwei\n\ndrei")]
    [InlineData(MailFieldKind.Number, "0", "0")]
    [InlineData(MailFieldKind.Number, "2.50", "2,5")]
    [InlineData(MailFieldKind.Number, "10.00", "10")]
    [InlineData(MailFieldKind.Number, "999999", "999999")]
    [InlineData(MailFieldKind.Number, "1234.05", "1234,05")]
    [InlineData(MailFieldKind.Date, "2027-02-03", "03.02.2027")]
    [InlineData(MailFieldKind.Choice, "Süd", "Süd")]
    [InlineData(MailFieldKind.YesNo, "Ja", "Ja")]
    [InlineData(MailFieldKind.YesNo, "Nein", "Nein")]
    public void ValuesAreFormattedIndependentOfTheServerCulture(MailFieldKind kind, string value, string expected)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            MailTemplate template = Simple("[{{ feld }}]", Field("feld", kind));

            Assert.Equal($"[{expected}]", Mail(template, Values([new MailValue("feld", kind, value)])).Body);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(MailFieldKind.Text)]
    [InlineData(MailFieldKind.MultilineText)]
    [InlineData(MailFieldKind.Number)]
    [InlineData(MailFieldKind.Choice)]
    [InlineData(MailFieldKind.Date)]
    public void MissingOptionalValueIsAnEmptyText(MailFieldKind kind)
    {
        MailTemplate template = Simple("""[{{ feld }}]{{ if feld == "" }}leer{{ end }}{{ if feld != "" }}voll{{ end }}""", Field("feld", kind));

        Assert.Equal("[]leer", Mail(template, Values([new MailValue("feld", kind, "")])).Body);
    }

    [Fact]
    public void EveryTextHasItsPlaceholders()
    {
        MailTemplate template = Example with
                                {
                                    Subject = "{{ datum }} {{ stelle }}",
                                    Fields = [Field("stelle", MailFieldKind.Text)],
                                    PositionLine = "{{ datum }} {{ stelle }} {{ produkt }}",
                                    Text = "{{ datum }} {{ stelle }}\n{{ positionen }}\n{{ for p in positionsliste }}<{{ p.menge }} {{ p.produkt }}>{{ end }}{{ positionsliste.size }}",
                                };

        OrderMail mail = Mail(
            template,
            new MailInput([Text("stelle", "K1")], [Position(Text("produkt", "A"), Number("menge", "1.5")), Position(Number("menge", "2"), Text("produkt", "B"))]));

        Assert.Equal("05.01.2027 K1", mail.Subject);
        Assert.Equal("05.01.2027 K1\n05.01.2027 K1 A\n05.01.2027 K1 B\n<1,5 A><2 B>2", mail.Body);
    }

    [Theory]
    [InlineData("Betreff", "{{ produkt }}", "x", "{{ positionen }}")]
    [InlineData("Betreff", "{{ positionen }}", "x", "{{ positionen }}")]
    [InlineData("Betreff", "{{ positionsliste }}", "x", "{{ positionen }}")]
    [InlineData("Zeile je Position", "x", "{{ positionen }}", "{{ positionen }}")]
    [InlineData("Zeile je Position", "x", "{{ positionsliste }}", "{{ positionen }}")]
    [InlineData("Zeile je Position", "x", "{{ unbekannt }}", "{{ positionen }}")]
    [InlineData("Text", "x", "x", "{{ positionen }}{{ produkt }}")]
    [InlineData("Text", "x", "x", "{{ for p in positionsliste }}{{ p.unbekannt }}{{ end }}")]
    public void PlaceholderAtTheWrongPlaceIsAnError(string name, string subject, string line, string text)
    {
        MailTemplate template = Example with { Subject = subject, PositionLine = line, Text = text };

        ErrorMessage preview = Assert.IsType<ErrorMessage>(MailTemplateRenderer.Preview(template, Today).Value);

        Assert.StartsWith($"{name}, Zeile 1, Spalte ", preview.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x", "{{ unbekannt }}", "{{ positionen }}", "Zeile je Position, Zeile 1, Spalte 4: Den Platzhalter „unbekannt“ gibt es hier nicht. Möglich sind: datum, produkt, menge.")]
    [InlineData("x", "{{ unbekannt ?? 1 }}", "{{ positionen }}", "Zeile je Position, Zeile 1, Spalte 4: Den Platzhalter „unbekannt“ gibt es hier nicht. Möglich sind: datum, produkt, menge.")]
    [InlineData("{{ menge }}", "x", "{{ positionen }}", "Betreff, Zeile 1, Spalte 4: Den Platzhalter „menge“ gibt es hier nicht. Möglich sind: datum.")]
    [InlineData("x", "x", "{{ positionen }}{{ Datum }}", "Text, Zeile 1, Spalte 20: Den Platzhalter „Datum“ gibt es hier nicht. Möglich sind: datum, positionen, positionsliste.")]
    [InlineData("x", "x", "{{ for p in positionsliste }}{{ p.nmae }}{{ end }}", "Text, Zeile 1, Spalte 35: Den Platzhalter „nmae“ gibt es hier nicht. Möglich sind: produkt, menge.")]
    [InlineData("x", "x", "{{ positionen }}{{ datum.jahr }}", "Text, Zeile 1, Spalte 26: Den Platzhalter „jahr“ gibt es hier nicht.")]
    public void UnknownPlaceholderIsExplainedWithThePossibleOnes(string subject, string line, string text, string message)
    {
        MailTemplate template = Example with { Subject = subject, PositionLine = line, Text = text };

        Assert.Equal(message, Assert.IsType<ErrorMessage>(MailTemplateRenderer.Preview(template, Today).Value).Message);
    }

    [Theory]
    [InlineData("{{ positionen }}\n{{ for }}")]
    [InlineData("{{ positionen }}\n{{ unbekannt }}")]
    [InlineData("{{ positionen }}\n{{ include 'datei' }}")]
    public void MistakeIsReportedWithItsPosition(string text)
    {
        ErrorMessage error = Assert.IsType<ErrorMessage>(MailTemplateRenderer.Preview(Example with { Text = text }, Today).Value);

        Assert.StartsWith("Text, Zeile 2, Spalte ", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{{ datum }}")]
    [InlineData("{{ 1 + 1 }} {{ unbekannt }}")]
    [InlineData("{% raw %} {{")]
    [InlineData("}}")]
    public void InputIsNeverExecuted(string value)
    {
        MailTemplate template = Example with { Subject = "{{ stelle }}", Fields = [Field("stelle", MailFieldKind.Text)], Text = "{{ stelle }}\n{{ positionen }}" };

        OrderMail mail = Mail(template, new MailInput([Text("stelle", value)], [Position(Text("produkt", value), Number("menge", "1"))]));

        Assert.Equal(value, mail.Subject);
        Assert.Equal($"{value}\n1 x {value}", mail.Body);
    }

    [Theory]
    [InlineData("{{ stelle | object.eval_template }}")]
    [InlineData("{{ stelle | object.eval }}")]
    [InlineData("{{ object.eval_template stelle }}")]
    public void TemplateCannotExecuteInputEither(string text)
    {
        MailTemplate template = Simple(text, Field("stelle", MailFieldKind.Text));

        Assert.IsType<ErrorMessage>(MailTemplateRenderer.Render(template, Values([Text("stelle", "1 + 1")]), Today).Value);
    }

    [Theory]
    [InlineData("eins\nzwei", "eins zwei")]
    [InlineData("eins\r\nzwei", "eins zwei")]
    [InlineData("eins\tzwei\n", "eins zwei")]
    public void SubjectHasOneLine(string value, string expected)
    {
        MailTemplate template = Simple("x", Field("hinweis", MailFieldKind.MultilineText)) with { Subject = "{{ hinweis }}" };

        Assert.Equal(expected, Mail(template, Values([new MailValue("hinweis", MailFieldKind.MultilineText, value)])).Subject);
    }

    [Fact]
    public void EmptyOrLongSubjectGivesNoMail()
    {
        MailTemplate template = Simple("x", Field("a", MailFieldKind.Text), Field("b", MailFieldKind.Text)) with { Subject = "{{ a }}{{ b }}" };

        ErrorMessage empty = Error(template, Values([Text("a", ""), Text("b", "  ")]));
        ErrorMessage tooLong = Error(template, Values([Text("a", new string('x', 200)), Text("b", "y")]));

        Assert.Contains("Betreff", empty.Message, StringComparison.Ordinal);
        Assert.Contains("Betreff", tooLong.Message, StringComparison.Ordinal);
        Assert.NotEqual(empty.Message, tooLong.Message);
        Assert.Equal(200, Mail(template, Values([Text("a", new string('x', 200)), Text("b", "")])).Subject.Length);
    }

    [Theory]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void TooLongLinkOmitsTheText(int length, bool isBodyInLink)
    {
        const string withoutBody = "mailto:buero@example.com?subject=Betreff";
        string text = new('x', length - withoutBody.Length - "&body=".Length);
        MailTemplate template = Simple(text) with { Recipient = "buero@example.com" };

        OrderMail mail = Mail(template, Values([]));

        Assert.Equal(isBodyInLink, mail.IsBodyInLink);
        Assert.Equal(isBodyInLink ? $"{withoutBody}&body={text}" : withoutBody, mail.Link);
        Assert.Equal(text, mail.Body);
    }

    [Fact]
    public void RecipientMayBeMissing() => Assert.Equal("mailto:?subject=Betreff&body=x", Mail(Simple("x"), Values([])).Link);

    public static TheoryData<string, MailInput> UnsuitableInput => new()
    {
        { "no positions", Input() },
        { "missing value", Input(Position(Text("produkt", "A"))) },
        { "additional value", Input(Position(Text("produkt", "A"), Number("menge", "1"), Text("farbe", "rot"))) },
        { "repeated value", Input(Position(Text("produkt", "A"), Text("produkt", "B"))) },
        { "renamed field", Input(Position(Text("artikel", "A"), Number("menge", "1"))) },
        { "changed kind", Input(Position(Text("produkt", "A"), Text("menge", "1"))) },
        { "required value is empty", Input(Position(Text("produkt", " "), Number("menge", "1"))) },
        { "invalid value", Input(Position(Text("produkt", "A"), Number("menge", "viel"))) },
        { "additional general value", new MailInput([Text("stelle", "1")], [Position(Text("produkt", "A"), Number("menge", "1"))]) },
        { "too many positions", Input([.. Enumerable.Repeat(Position(Text("produkt", "A"), Number("menge", "1")), 101)]) },
    };

    [Theory]
    [MemberData(nameof(UnsuitableInput), DisableDiscoveryEnumeration = true)]
    public void UnsuitableInputAsksToOpenTheFormAgain(string reason, MailInput input)
        => Assert.True(Error(Example, input).Message.Contains("erneut öffnen", StringComparison.Ordinal), reason);

    [Fact]
    public void PositionsWithoutPositionFieldsAreUnsuitable()
        => Assert.Contains("erneut öffnen", Error(Simple("x"), Input(Position(Text("produkt", "A")))).Message, StringComparison.Ordinal);

    [Fact]
    public void HundredPositionsFitInAnyOrderOfTheirValues()
    {
        OrderMail mail = Mail(Example, Input([.. Enumerable.Range(1, 100).Select(number => Position(Number("menge", $"{number}"), Text("produkt", "A")))]));

        Assert.Equal(100, mail.Body.Split('\n').Count(line => line.EndsWith(" x A", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("{{ while true }}x{{ end }}")]
    [InlineData("{{ for a in 1..9000 }}{{ stelle }}{{ end }}")]
    public void TemplateCannotBlockTheServer(string text)
    {
        MailTemplate template = Simple(text, Field("stelle", MailFieldKind.MultilineText));

        Assert.False(string.IsNullOrWhiteSpace(Error(template, Values([new MailValue("stelle", MailFieldKind.MultilineText, new string('x', 2000))])).Message));
    }

    [Fact]
    public void LinesOfAllPositionsAreLimitedTogether()
    {
        MailTemplate template = Example with { PositionLine = "{{ for a in 1..400 }}{{ produkt }}{{ end }}" };
        MailPosition[] positions = [.. Enumerable.Repeat(Position(Text("produkt", new string('x', 200)), Number("menge", "1")), 2)];

        Assert.False(string.IsNullOrWhiteSpace(Error(template, Input(positions)).Message));
    }

    [Fact]
    public void PreviewUsesDefaultsAndTwoPositions()
    {
        MailTemplate template = Example with
                                {
                                    Subject = "{{ tag }} {{ stelle }}",
                                    Fields =
                                    [
                                        Field("stelle", MailFieldKind.Text) with { DefaultValue = "4711" },
                                        Field("tag", MailFieldKind.Date) with { DefaultValue = MailField.Today },
                                        Field("ort", MailFieldKind.Choice) with { Options = ["Nord", "Süd"], DefaultValue = "Süd" },
                                        Field("express", MailFieldKind.YesNo) with { DefaultValue = MailField.Yes },
                                        Field("abholen", MailFieldKind.YesNo),
                                    ],
                                    PositionFields = [Field("produkt", MailFieldKind.Text) with { DefaultValue = "Toner" }, Field("menge", MailFieldKind.Number) with { DefaultValue = "2.5" }],
                                    Text = "{{ positionen }}\n{{ ort }} {{ express }} {{ abholen }}",
                                };

        MailPreview preview = Assert.IsType<MailPreview>(MailTemplateRenderer.Preview(template, Today).Value);

        Assert.Equal("05.01.2027 4711", preview.Subject);
        Assert.Equal("2,5 x Toner\n2,5 x Toner\nSüd Ja Nein", preview.Body);
    }

    [Fact]
    public void PreviewFindsASampleForEveryKind()
    {
        MailTemplate template = Simple(
            """{{ for w in [text, mehr, zahl, ort, tag, schalter] }}{{ if w == "" }}leer{{ end }}{{ end }}{{ ort }}{{ tag }}""",
            Field("text", MailFieldKind.Text), Field("mehr", MailFieldKind.MultilineText), Field("zahl", MailFieldKind.Number),
            Field("ort", MailFieldKind.Choice) with { Options = ["Nord", "Süd"] }, Field("tag", MailFieldKind.Date), Field("schalter", MailFieldKind.YesNo));

        Assert.Equal("Nord05.01.2027", Assert.IsType<MailPreview>(MailTemplateRenderer.Preview(template, Today).Value).Body);
    }

    /// <summary>The preview shows only one variant, but both are tried.</summary>
    [Theory]
    [InlineData("""{{ if hinweis == "" }}{{ unbekannt }}{{ end }}""")]
    [InlineData("""{{ if hinweis != "" }}{{ unbekannt }}{{ end }}""")]
    [InlineData("""{{ if express == "Ja" }}{{ unbekannt }}{{ end }}""")]
    [InlineData("""{{ if express == "Nein" }}{{ unbekannt }}{{ end }}""")]
    public void MistakeIsFoundWithAndWithoutTheOptionalFields(string text)
    {
        MailTemplate template = Simple(text, Field("hinweis", MailFieldKind.Text), Field("express", MailFieldKind.YesNo));

        Assert.Contains("unbekannt", Assert.IsType<ErrorMessage>(MailTemplateRenderer.Preview(template, Today).Value).Message, StringComparison.Ordinal);
    }

    /// <summary>Scriban would read a keyword as something else than the value of the field.</summary>
    [Theory]
    [InlineData("date")]
    [InlineData("string")]
    [InlineData("object")]
    [InlineData("include")]
    [InlineData("empty")]
    [InlineData("size")]
    [InlineData("elseif")]
    public void OtherNamesOfScribanAreUsable(string placeholder)
    {
        Assert.Null(MailRules.CheckPlaceholder(placeholder));
        MailTemplate template = Simple($"{{{{ {placeholder} }}}}{{{{ if {placeholder} == \"A\" }}}}!{{{{ end }}}}", Field(placeholder, MailFieldKind.Text));

        Assert.Equal("A!", Mail(template, Values([Text(placeholder, "A")])).Body);
    }

    private static OrderMail Mail(MailTemplate template, MailInput input)
    {
        object? result = MailTemplateRenderer.Render(template, input, Today).Value;
        Assert.True(result is OrderMail, (result as ErrorMessage)?.Message);
        return (OrderMail)result!;
    }

    private static ErrorMessage Error(MailTemplate template, MailInput input) => Assert.IsType<ErrorMessage>(MailTemplateRenderer.Render(template, input, Today).Value);

    private static MailTemplate Simple(string text, params MailField[] fields) => new(EntityId.CreateNew(), "Test", "", "Betreff", [.. fields], [], "", text);

    private static MailField Field(string placeholder, MailFieldKind kind) => new(placeholder, placeholder, kind, false, "", kind == MailFieldKind.Choice ? ["Süd"] : []);

    private static MailInput Input(params MailPosition[] positions) => new([], [.. positions]);

    private static MailInput Values(ImmutableList<MailValue> values) => new(values, []);

    private static MailPosition Position(params MailValue[] values) => new([.. values]);

    private static MailValue Text(string placeholder, string value) => new(placeholder, MailFieldKind.Text, value);

    private static MailValue Number(string placeholder, string value) => new(placeholder, MailFieldKind.Number, value);
}
