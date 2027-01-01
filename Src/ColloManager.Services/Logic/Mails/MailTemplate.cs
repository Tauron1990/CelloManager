using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Mails;

/// <summary>A template for mails, shared by all clients. Its property names are part of the stored data.</summary>
/// <param name="Id">Stays the same when the template is renamed.</param>
/// <param name="Name">Unique without regard to upper and lower case.</param>
/// <param name="Recipient">One mail address, or empty to complete it in the mail program.</param>
/// <param name="Subject">The Scriban template of the subject.</param>
/// <param name="Fields">The general fields.</param>
/// <param name="PositionFields">The fields of each position; without them the mail has no positions.</param>
/// <param name="PositionLine">The Scriban template of the line of each position, empty without position fields.</param>
/// <param name="Text">The Scriban template of the text.</param>
public sealed record MailTemplate(
    EntityId Id,
    string Name,
    string Recipient,
    string Subject,
    ImmutableList<MailField> Fields,
    ImmutableList<MailField> PositionFields,
    string PositionLine,
    string Text) : IHasId
{
    public const int MaxFields = 20;

    public const int MaxPositionFields = 10;

    public const int MaxPositions = 100;

    /// <summary>The start of a new template, which still needs a name.</summary>
    public static MailTemplate CreateExample()
        => new(
            EntityId.CreateNew(),
            string.Empty,
            string.Empty,
            "Bestellung",
            [],
            [
                new MailField("Produkt", "produkt", MailFieldKind.Text, IsRequired: true, string.Empty, []),
                new MailField("Menge", "menge", MailFieldKind.Number, IsRequired: true, "1", []),
            ],
            "{{ menge }} x {{ produkt }}",
            """
            Guten Tag,

            bitte liefern Sie:
            {{ positionen }}

            Mit freundlichen Grüßen
            """.ReplaceLineEndings("\n"));

    /// <summary>False if a property was missing in the JSON, which makes it null in spite of its type.</summary>
    public bool IsComplete()
        // Properties missing in the JSON are null in spite of their type.
        => Id.IsInitialized()
        && Name is not null
        && Recipient is not null
        && Subject is not null
        && PositionLine is not null
        && Text is not null
        && AreComplete(Fields)
        && AreComplete(PositionFields);

    /// <summary>
    ///     Returns the first reason for the user why the template must not be saved, or null if it is valid. Only the server
    ///     checks the syntax of the texts and compares the name with the other templates.
    /// </summary>
    public string? FindProblem()
    {
        if(!IsComplete())
        {
            return "Die Vorlage ist unvollständig.";
        }

        bool hasPositionFields = !PositionFields.IsEmpty;
        return Prefix("Name: ", MailRules.CheckName(Name))
            ?? Prefix("Empfänger: ", MailRules.CheckRecipient(Recipient))
            ?? Prefix("Betreff: ", MailRules.CheckSubject(Subject))
            ?? FindFieldProblem()
            ?? Prefix("Zeile je Position: ", MailRules.CheckPositionLine(PositionLine, hasPositionFields))
            ?? Prefix("Text: ", MailRules.CheckText(Text, hasPositionFields));
    }

    // The generated equality would compare only the references of the lists.
    public bool Equals(MailTemplate? other)
        => other is not null
        && Id == other.Id
        && string.Equals(Name, other.Name, StringComparison.Ordinal)
        && string.Equals(Recipient, other.Recipient, StringComparison.Ordinal)
        && string.Equals(Subject, other.Subject, StringComparison.Ordinal)
        && string.Equals(PositionLine, other.PositionLine, StringComparison.Ordinal)
        && string.Equals(Text, other.Text, StringComparison.Ordinal)
        && Fields.SequenceEqual(other.Fields)
        && PositionFields.SequenceEqual(other.PositionFields);

    public override int GetHashCode() => HashCode.Combine(Id, Name, Recipient, Subject, PositionLine, Text, Fields.Count, PositionFields.Count);

    private string? FindFieldProblem()
    {
        if(Fields.Count > MaxFields)
        {
            return $"Es sind höchstens {MaxFields} allgemeine Felder erlaubt.";
        }

        if(PositionFields.Count > MaxPositionFields)
        {
            return $"Es sind höchstens {MaxPositionFields} Felder je Position erlaubt.";
        }

        HashSet<string> placeholders = new(StringComparer.Ordinal);
        foreach(MailField field in Fields.Concat(PositionFields))
        {
            string? problem = field.FindProblem() ?? (placeholders.Add(field.Placeholder) ? null : MailRules.DuplicatePlaceholder);
            if(problem is not null)
            {
                return $"Feld „{field.Label}“: {problem}";
            }
        }

        return null;
    }

    private static string? Prefix(string part, string? problem) => problem is null ? null : part + problem;

    private static bool AreComplete(ImmutableList<MailField>? fields) => fields is not null && fields.TrueForAll(field => field is not null && field.IsComplete());
}
