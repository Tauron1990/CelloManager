// ReSharper disable All

using System.Collections.Immutable;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Mails;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class MailTemplateRulesTests
{
    private static readonly MailField Number = Field(MailFieldKind.Number);
    private static readonly MailField Choice = Field(MailFieldKind.Choice) with { Options = ["Nord", "Süd"] };

    private static readonly MailTemplate Valid = new(
        EntityId.CreateNew(),
        "Büromaterial",
        "buero@example.com",
        "Bestellung {{ datum }}",
        [Field(MailFieldKind.Text, "kostenstelle") with { DefaultValue = "4711" }],
        [Field(MailFieldKind.Text, "produkt"), Field(MailFieldKind.Number, "menge") with { DefaultValue = "1" }],
        "{{ menge }} x {{ produkt }}",
        "Bitte liefern:\n{{ positionen }}");

    [Fact]
    public void NewTemplateStartsWithTheExampleAndOnlyNeedsAName()
    {
        MailTemplate example = MailTemplate.CreateExample();

        Assert.Equal(("", "", "Bestellung", "{{ menge }} x {{ produkt }}"), (example.Name, example.Recipient, example.Subject, example.PositionLine));
        Assert.Equal("Guten Tag,\n\nbitte liefern Sie:\n{{ positionen }}\n\nMit freundlichen Grüßen", example.Text);
        Assert.Empty(example.Fields);
        Assert.Equal(
            [
                new MailField("Produkt", "produkt", MailFieldKind.Text, true, "", []),
                new MailField("Menge", "menge", MailFieldKind.Number, true, "1", []),
            ],
            example.PositionFields);
        Assert.NotEqual(example.Id, MailTemplate.CreateExample().Id);
        Assert.NotNull(example.FindProblem());
        Assert.Null((example with { Name = "Neu" }).FindProblem());
    }

    public static TheoryData<string, MailTemplate> ValidTemplates => new()
    {
        { "complete", Valid },
        { "no recipient", Valid with { Recipient = "" } },
        { "longest texts", Valid with { Name = new string('n', 100), Subject = new string('s', 200), PositionLine = new string('z', 500), Text = Fill("{{ positionen }}", 10_000) } },
        { "no fields at all", Valid with { Fields = [], PositionFields = [], PositionLine = "", Text = "Hallo" } },
        { "most fields", Valid with { Fields = Many(20, "a"), PositionFields = Many(10, "b") } },
        { "list instead of lines", Valid with { Text = "{{ for p in positionsliste }}{{ p.menge }}{{ end }}" } },
        { "whitespace control", Valid with { Text = "{{~ positionen ~}}" } },
        { "tab in the text", Valid with { Text = "\t{{ positionen }}" } },
    };

    [Theory]
    [MemberData(nameof(ValidTemplates), DisableDiscoveryEnumeration = true)]
    public void ValidTemplateHasNoProblem(string reason, MailTemplate template) => Assert.True(template.FindProblem() is null, $"{reason}: {template.FindProblem()}");

    public static TheoryData<string, MailTemplate> InvalidTemplates => new()
    {
        { "Name", Valid with { Name = " " } },
        { "Name", Valid with { Name = new string('n', 101) } },
        { "Name", Valid with { Name = "eins\nzwei" } },
        { "Empfänger", Valid with { Recipient = "kein-empfaenger" } },
        { "Empfänger", Valid with { Recipient = "a@example.com,b@example.com" } },
        { "Empfänger", Valid with { Recipient = "Name <a@example.com>" } },
        { "Betreff", Valid with { Subject = "" } },
        { "Betreff", Valid with { Subject = "eins\nzwei" } },
        { "Betreff", Valid with { Subject = new string('s', 201) } },
        { "Felder", Valid with { Fields = Many(21, "a") } },
        { "Felder", Valid with { PositionFields = Many(11, "b") } },
        { "Feld", Valid with { Fields = [Field(MailFieldKind.Text) with { Label = "" }] } },
        { "Feld", Valid with { Fields = [Field(MailFieldKind.Text) with { Label = new string('l', 101) }] } },
        { "Feld", Valid with { Fields = [Field((MailFieldKind)99)] } },
        { "Feld", Valid with { Fields = [Field(MailFieldKind.Text, "doppelt"), Field(MailFieldKind.Date, "doppelt")] } },
        { "Feld", Valid with { Fields = [Field(MailFieldKind.Text, "menge")] } },
        { "Zeile je Position", Valid with { PositionLine = "" } },
        { "Zeile je Position", Valid with { PositionLine = "eins\nzwei" } },
        { "Zeile je Position", Valid with { PositionLine = new string('z', 501) } },
        { "Zeile je Position", Valid with { PositionFields = [], Text = "Hallo" } },
        { "Text", Valid with { Text = " \n" } },
        { "Text", Valid with { Text = Fill("{{ positionen }}", 10_001) } },
        { "Text", Valid with { Text = "Hallo" } },
        { "Text", Valid with { Text = "Die positionen fehlen {{ datum }} hier: positionsliste" } },
        { "Text", Valid with { Text = "{{ positionen_alt }}" } },
    };

    [Theory]
    [MemberData(nameof(InvalidTemplates), DisableDiscoveryEnumeration = true)]
    public void InvalidTemplateIsExplainedWithTheAffectedPart(string part, MailTemplate template)
    {
        string? problem = template.FindProblem();

        Assert.NotNull(problem);
        Assert.Contains(part, problem, StringComparison.Ordinal);
    }

    public static TheoryData<MailTemplate> IncompleteTemplates =>
    [
        Valid with { Name = null! },
        Valid with { Recipient = null! },
        Valid with { Subject = null! },
        Valid with { Fields = null! },
        Valid with { Fields = [null!] },
        Valid with { Fields = [Field(MailFieldKind.Text) with { Placeholder = null! }] },
        Valid with { PositionFields = null! },
        Valid with { PositionFields = [Field(MailFieldKind.Text) with { DefaultValue = null! }] },
        Valid with { PositionFields = [Choice with { Options = null! }] },
        Valid with { PositionFields = [Choice with { Options = [null!] }] },
        Valid with { PositionLine = null! },
        Valid with { Text = null! },
    ];

    [Theory]
    [MemberData(nameof(IncompleteTemplates), DisableDiscoveryEnumeration = true)]
    public void IncompleteTemplateIsNoticed(MailTemplate template)
    {
        Assert.False(template.IsComplete());
        Assert.False(string.IsNullOrWhiteSpace(template.FindProblem()));
    }

    [Fact]
    public void CompletenessDoesNotDependOnTheRules()
    {
        Assert.True(Valid.IsComplete());
        Assert.True((Valid with { Name = "", Text = "" }).IsComplete());
    }

    [Theory]
    [InlineData("a", true)]
    [InlineData("liefer_adresse2", true)]
    [InlineData("date", true)]
    [InlineData("", false)]
    [InlineData("2menge", false)]
    [InlineData("_menge", false)]
    [InlineData("Menge", false)]
    [InlineData("menü", false)]
    [InlineData("liefer-adresse", false)]
    [InlineData("liefer adresse", false)]
    [InlineData("menge\n", false)]
    [InlineData("datum", false)]
    [InlineData("positionen", false)]
    [InlineData("positionsliste", false)]
    [InlineData("if", false)]
    [InlineData("for", false)]
    [InlineData("in", false)]
    [InlineData("end", false)]
    [InlineData("this", false)]
    [InlineData("null", false)]
    [InlineData("true", false)]
    public void PlaceholdersAreLimited(string placeholder, bool isValid) => Assert.Equal(isValid, MailRules.CheckPlaceholder(placeholder) is null);

    [Fact]
    public void PlaceholderHasAtMostFiftyCharacters()
    {
        Assert.Null(MailRules.CheckPlaceholder(new string('a', 50)));
        Assert.NotNull(MailRules.CheckPlaceholder(new string('a', 51)));
    }

    [Theory]
    [InlineData("Liefer-Adresse", "liefer_adresse")]
    [InlineData("  Menge (Stück) ", "menge_stueck")]
    [InlineData("Größe Öl Ähre ß", "groesse_oel_aehre_ss")]
    [InlineData("Café", "cafe")]
    [InlineData("2. Wahl", "wahl")]
    [InlineData("!?", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void PlaceholderIsSuggestedFromTheLabel(string? label, string expected) => Assert.Equal(expected, MailRules.SuggestPlaceholder(label));

    [Fact]
    public void LongSuggestionIsCut() => Assert.Equal(new string('a', 49), MailRules.SuggestPlaceholder(new string('a', 49) + " bcd"));

    [Theory]
    [InlineData(MailFieldKind.Text, "4711 \t Süd", true)]
    [InlineData(MailFieldKind.Text, "eins\nzwei", false)]
    [InlineData(MailFieldKind.Text, "a\u0001", false)]
    [InlineData(MailFieldKind.MultilineText, "eins\nzwei", true)]
    [InlineData(MailFieldKind.MultilineText, "a\u0001", false)]
    [InlineData(MailFieldKind.Number, "0", true)]
    [InlineData(MailFieldKind.Number, "2.5", true)]
    [InlineData(MailFieldKind.Number, "0.25", true)]
    [InlineData(MailFieldKind.Number, "999999", true)]
    [InlineData(MailFieldKind.Number, "999999.01", false)]
    [InlineData(MailFieldKind.Number, "1000000", false)]
    [InlineData(MailFieldKind.Number, "1.255", false)]
    [InlineData(MailFieldKind.Number, "-1", false)]
    [InlineData(MailFieldKind.Number, "2,5", false)]
    [InlineData(MailFieldKind.Number, "viel", false)]
    [InlineData(MailFieldKind.Choice, "Süd", true)]
    [InlineData(MailFieldKind.Choice, "süd", false)]
    [InlineData(MailFieldKind.Choice, "West", false)]
    [InlineData(MailFieldKind.Date, "2028-02-29", true)]
    [InlineData(MailFieldKind.Date, "2027-02-29", false)]
    [InlineData(MailFieldKind.Date, "15.01.2027", false)]
    [InlineData(MailFieldKind.Date, "today", false)]
    [InlineData(MailFieldKind.YesNo, "Ja", true)]
    [InlineData(MailFieldKind.YesNo, "Nein", true)]
    [InlineData(MailFieldKind.YesNo, "", false)]
    [InlineData(MailFieldKind.YesNo, "true", false)]
    public void ValuesFollowTheRulesOfTheirKind(MailFieldKind kind, string value, bool isValid)
        => Assert.Equal(isValid, MailRules.CheckValue(Field(kind) with { Options = kind == MailFieldKind.Choice ? Choice.Options : [] }, value) is null);

    [Fact]
    public void TextValuesHaveAMaximumLength()
    {
        Assert.Null(MailRules.CheckValue(Field(MailFieldKind.Text), new string('x', 200)));
        Assert.NotNull(MailRules.CheckValue(Field(MailFieldKind.Text), new string('x', 201)));
        Assert.Null(MailRules.CheckValue(Field(MailFieldKind.MultilineText), new string('x', 2000)));
        Assert.NotNull(MailRules.CheckValue(Field(MailFieldKind.MultilineText), new string('x', 2001)));
    }

    [Theory]
    [InlineData(MailFieldKind.Text)]
    [InlineData(MailFieldKind.MultilineText)]
    [InlineData(MailFieldKind.Number)]
    [InlineData(MailFieldKind.Choice)]
    [InlineData(MailFieldKind.Date)]
    public void OnlyRequiredFieldsNeedAValue(MailFieldKind kind)
    {
        MailField field = Field(kind) with { Options = kind == MailFieldKind.Choice ? Choice.Options : [] };

        Assert.Null(MailRules.CheckValue(field, ""));
        Assert.NotNull(MailRules.CheckValue(field with { IsRequired = true }, ""));
        Assert.NotNull(MailRules.CheckValue(field with { IsRequired = true }, " "));
    }

    [Theory]
    [InlineData(MailFieldKind.Text, "4711", true)]
    [InlineData(MailFieldKind.Text, "eins\nzwei", false)]
    [InlineData(MailFieldKind.Number, "2.5", true)]
    [InlineData(MailFieldKind.Number, "viel", false)]
    [InlineData(MailFieldKind.Choice, "Nord", true)]
    [InlineData(MailFieldKind.Choice, "West", false)]
    [InlineData(MailFieldKind.Date, "today", true)]
    [InlineData(MailFieldKind.Date, "2027-01-15", false)]
    [InlineData(MailFieldKind.YesNo, "Ja", true)]
    [InlineData(MailFieldKind.YesNo, "true", false)]
    public void DefaultFollowsTheRulesOfItsKind(MailFieldKind kind, string value, bool isValid)
    {
        MailField field = Field(kind) with { Options = kind == MailFieldKind.Choice ? Choice.Options : [], IsRequired = true };

        Assert.Equal(isValid, (field with { DefaultValue = value }).FindProblem() is null);
        Assert.Null(field.FindProblem());
    }

    [Fact]
    public void ChoiceHasDifferentEntries()
    {
        Assert.Null(Choice.FindProblem());
        Assert.Null((Choice with { Options = [.. Enumerable.Range(1, 50).Select(number => number.ToString())] }).FindProblem());
        Assert.Null((Choice with { Options = [new string('x', 200)] }).FindProblem());
        Assert.NotNull((Choice with { Options = [] }).FindProblem());
        Assert.NotNull((Choice with { Options = [.. Enumerable.Range(1, 51).Select(number => number.ToString())] }).FindProblem());
        Assert.NotNull((Choice with { Options = [new string('x', 201)] }).FindProblem());
        Assert.NotNull((Choice with { Options = ["Nord", "Nord"] }).FindProblem());
        Assert.NotNull((Choice with { Options = ["Nord", " "] }).FindProblem());
        Assert.NotNull((Number with { Options = ["Nord"] }).FindProblem());
    }

    [Fact]
    public void TemplatesAreComparedByTheirContent()
    {
        MailTemplate copy = Valid with { Fields = [.. Valid.Fields.Select(field => field with { Options = [.. field.Options] })], PositionFields = [.. Valid.PositionFields] };

        Assert.Equal(Valid, copy);
        Assert.Equal(Valid.GetHashCode(), copy.GetHashCode());
        Assert.Equal(new MailTemplateList([Valid], true), new MailTemplateList([copy], true));
        Assert.NotEqual(Valid, Valid with { Name = "Anders" });
        Assert.NotEqual(Valid, Valid with { Id = EntityId.CreateNew() });
        Assert.NotEqual(Valid, Valid with { Text = Valid.Text + " " });
        Assert.NotEqual(Valid, Valid with { Fields = [Valid.Fields[0] with { IsRequired = true }] });
        Assert.NotEqual(Valid, Valid with { PositionFields = [.. Valid.PositionFields.Reverse()] });
        Assert.NotEqual(Choice, Choice with { Options = ["Nord", "West"] });
        Assert.NotEqual(new MailTemplateList([], true), new MailTemplateList([], false));
    }

    private static MailField Field(MailFieldKind kind, string placeholder = "feld") => new("Feld", placeholder, kind, false, "", []);

    private static ImmutableList<MailField> Many(int count, string prefix) => [.. Enumerable.Range(1, count).Select(number => Field(MailFieldKind.Text, $"{prefix}{number}"))];

    private static string Fill(string start, int length) => start.PadRight(length, 'x');
}
