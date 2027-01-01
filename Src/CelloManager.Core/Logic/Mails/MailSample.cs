using System.Collections.Immutable;
using System.Globalization;
using ColloManager.Services.Logic.Mails;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Sample input with which a template is tried.</summary>
internal static class MailSample
{
    private const int Positions = 2;

    public static MailInput CreateFull(MailTemplate template, DateOnly today)
        => Create(template, field => FullValue(field, today));

    /// <summary>Optional fields are empty and yes/no has the other value than in the full sample.</summary>
    public static MailInput CreateMinimal(MailTemplate template, DateOnly today)
        => Create(template, field => MinimalValue(field, today));

    private static MailInput Create(MailTemplate template, Func<MailField, string> value)
    {
        MailPosition position = new(CreateValues(template.PositionFields, value));
        return new MailInput(
            CreateValues(template.Fields, value),
            template.PositionFields.IsEmpty ? [] : [.. Enumerable.Repeat(position, Positions)]);
    }

    private static ImmutableList<MailValue> CreateValues(ImmutableList<MailField> fields, Func<MailField, string> value)
        => [.. fields.Select(field => new MailValue(field.Placeholder, field.Kind, value(field)))];

    private static string FullValue(MailField field, DateOnly today)
    {
        if(field.Kind == MailFieldKind.Date)
        {
            return today.ToString(MailRules.DateFormat, CultureInfo.InvariantCulture);
        }

        if(field.DefaultValue.Length > 0)
        {
            return field.DefaultValue;
        }

        return field.Kind switch
        {
            MailFieldKind.Number => "1",
            MailFieldKind.YesNo => MailField.No,
            MailFieldKind.Choice => field.Options[0],
            MailFieldKind.MultilineText => "Beispieltext\nZweite Zeile",
            _ => "Beispiel",
        };
    }

    private static string MinimalValue(MailField field, DateOnly today)
    {
        if(field.Kind == MailFieldKind.YesNo)
        {
            return string.Equals(FullValue(field, today), MailField.Yes, StringComparison.Ordinal) ? MailField.No : MailField.Yes;
        }

        return field.IsRequired ? FullValue(field, today) : string.Empty;
    }
}
