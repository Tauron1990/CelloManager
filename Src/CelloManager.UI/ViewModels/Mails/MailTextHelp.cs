using System.Collections.Immutable;
using ColloManager.Services.Logic.Mails;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>Explains which placeholders one text of a template can use.</summary>
public sealed record MailTextHelp(string Name, string? Note, ImmutableList<MailPlaceholder> Placeholders, string? LoopExample)
{
    private const string PositionFieldsNote = "Die Felder je Position gibt es hier nicht; sie gehören in die „Zeile je Position“.";

    /// <summary>Uses the current fields of the editor. Fields without a valid placeholder are left out.</summary>
    public static MailTextHelp Create(MailTextKind text, MailTemplate template)
    {
        bool hasPositions = !template.PositionFields.IsEmpty;
        ImmutableList<MailPlaceholder> positionFields = FromFields(template.PositionFields);
        ImmutableList<MailPlaceholder> general =
        [
            new MailPlaceholder(Write(MailRules.DatePlaceholder), "heutiges Datum als TT.MM.JJJJ"),
            .. FromFields(template.Fields),
        ];

        return text switch
        {
            MailTextKind.PositionLine => new MailTextHelp(
                GetName(text), "Die Zeile steht in der E-Mail einmal für jede Position.", general.AddRange(positionFields), LoopExample: null),
            MailTextKind.Text when hasPositions => new MailTextHelp(
                GetName(text),
                PositionFieldsNote,
                general.AddRange(
                [
                    new MailPlaceholder(Write(MailRules.PositionsPlaceholder), "die Zeilen aller Positionen untereinander"),
                    new MailPlaceholder(Write(MailRules.PositionListPlaceholder), "Liste der Positionen für eigene Schleifen; jede enthält ihre Felder"),
                ]),
                CreateLoop(template.PositionFields)),
            _ => new MailTextHelp(GetName(text), hasPositions ? PositionFieldsNote : null, general, LoopExample: null),
        };
    }

    public static string GetName(MailTextKind text)
        => text switch
        {
            MailTextKind.Subject => "Betreff",
            MailTextKind.PositionLine => "Zeile je Position",
            _ => "Text",
        };

    private static ImmutableList<MailPlaceholder> FromFields(ImmutableList<MailField> fields)
        => [.. fields.Where(HasPlaceholder).Select(field => new MailPlaceholder(Write(field.Placeholder), $"Feld „{field.Label}“"))];

    private static string? CreateLoop(ImmutableList<MailField> fields)
        => fields.Find(HasPlaceholder) is { } field
            ? $"{{{{ for position in {MailRules.PositionListPlaceholder} }}}}{{{{ position.{field.Placeholder} }}}} {{{{ end }}}}"
            : null;

    private static bool HasPlaceholder(MailField field) => MailRules.CheckPlaceholder(field.Placeholder) is null;

    private static string Write(string placeholder) => $"{{{{ {placeholder} }}}}";
}
