using ColloManager.Services.Logic.Mails;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>Explains which removed fields the texts of a template still use. The server would reject such a template.</summary>
public static class MailRemovedFields
{
    /// <summary>Returns null if no text uses a removed general field.</summary>
    public static string? ExplainGeneral(MailTemplate template, IReadOnlyDictionary<string, string> removed)
        => Join(removed.Where(field => !Has(template.Fields, field.Key))
                       .Select(field => Explain(
                                   field,
                                   [
                                       (MailTextKind.Subject, MailPlaceholderReferences.UsesVariable(template.Subject, field.Key)),
                                       (MailTextKind.PositionLine, IsMissingInLine(template, field.Key)),
                                       (MailTextKind.Text, MailPlaceholderReferences.UsesVariable(template.Text, field.Key)),
                                   ])));

    /// <summary>Returns null if no text uses a removed field of the positions, or the positions although there are none.</summary>
    public static string? ExplainPositions(MailTemplate template, IReadOnlyDictionary<string, string> removed)
        => template.PositionFields.IsEmpty
            ? Join(new[] { MailRules.PositionsPlaceholder, MailRules.PositionListPlaceholder }
                  .Where(name => MailPlaceholderReferences.UsesVariable(template.Text, name))
                  .Select(name => $"Ohne Felder je Position gibt es keine Positionen, aber {{{{ {name} }}}} steht noch in: {MailTextHelp.GetName(MailTextKind.Text)}."))
            : Join(removed.Where(field => !Has(template.PositionFields, field.Key))
                          .Select(field => Explain(
                                      field,
                                      [
                                          (MailTextKind.PositionLine, IsMissingInLine(template, field.Key)),
                                          (MailTextKind.Text, MailPlaceholderReferences.UsesMember(template.Text, field.Key)),
                                      ])));

    // The line can use the fields of both lists.
    private static bool IsMissingInLine(MailTemplate template, string placeholder)
        => !Has(template.Fields, placeholder) && !Has(template.PositionFields, placeholder) && MailPlaceholderReferences.UsesVariable(template.PositionLine, placeholder);

    private static bool Has(IEnumerable<MailField> fields, string placeholder)
        => fields.Any(field => string.Equals(field.Placeholder, placeholder, StringComparison.Ordinal));

    private static string? Explain(KeyValuePair<string, string> field, IEnumerable<(MailTextKind Text, bool IsUsed)> texts)
    {
        string[] names = [.. texts.Where(text => text.IsUsed).Select(text => MailTextHelp.GetName(text.Text))];
        return names.Length == 0
            ? null
            : $"„{field.Value}“ ist entfernt, aber {{{{ {field.Key} }}}} steht noch in: {string.Join(", ", names)}.";
    }

    private static string? Join(IEnumerable<string?> reasons)
    {
        string text = string.Join('\n', reasons.Where(reason => reason is not null));
        return text.Length == 0 ? null : text;
    }
}
