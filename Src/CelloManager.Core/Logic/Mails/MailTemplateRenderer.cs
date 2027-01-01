using System.Collections.Immutable;
using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Scriban;
using Scriban.Runtime;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Turns a mail template and the input of its form into a mail. It expects templates that fulfill the rules.</summary>
public static class MailTemplateRenderer
{
    private const string ErrorName = "E-Mail";

    private static readonly CultureInfo German = GermanCulture.Culture;

    /// <summary>Returns the mail, or an error with a reason for the user.</summary>
    public static OrderMailResult Render(MailTemplate template, MailInput input, DateOnly today)
    {
        if(!Fits(template, input))
        {
            return CreateError("Die Eingaben passen nicht mehr zur Vorlage, weil sie inzwischen geändert wurde. Bitte das Formular schließen und erneut öffnen.");
        }

        try
        {
            MailPreview mail = RenderTexts(template, input, today);
            if(mail.Subject.Length == 0)
            {
                return CreateError("Der Betreff ist mit diesen Eingaben leer.");
            }

            return mail.Subject.Length > MailRules.MaxSubjectLength
                ? CreateError($"Der Betreff ist mit diesen Eingaben länger als {MailRules.MaxSubjectLength} Zeichen.")
                : MailLink.Create(template.Recipient, mail.Subject, mail.Body);
        }
        catch (TemplateTextException error)
        {
            return CreateError(error.Message);
        }
    }

    /// <summary>Tries the template with sample values, with all fields and without the optional ones. Returns the mail with all fields, or an error.</summary>
    public static MailPreviewResult Preview(MailTemplate template, DateOnly today)
    {
        try
        {
            MailPreview full = RenderTexts(template, MailSample.CreateFull(template, today), today);
            _ = RenderTexts(template, MailSample.CreateMinimal(template, today), today);
            return full;
        }
        catch (TemplateTextException error)
        {
            return CreateError(error.Message);
        }
    }

    // The rendered lines and the input are only values of the next template, so that they are never executed themselves.
    private static MailPreview RenderTexts(MailTemplate template, MailInput input, DateOnly today)
    {
        using CancellationTokenSource timeout = new(TemplateText.MaxDuration);
        KeyValuePair<string, object>[] general =
        [
            new(MailRules.DatePlaceholder, FormatDate(today)),
            .. input.Values.Select(Format),
        ];

        string subject = TemplateText.Render(template.Subject, CreateContext(general, timeout.Token), "Betreff");
        KeyValuePair<string, object>[] positions = template.PositionFields.IsEmpty
            ? []
            :
            [
                new(MailRules.PositionsPlaceholder, RenderLines(template.PositionLine, general, input.Positions, timeout.Token)),
                new(MailRules.PositionListPlaceholder, new ScriptArray(input.Positions.Select(position => CreateObject(position.Values.Select(Format))))),
            ];
        string body = TemplateText.Render(template.Text, CreateContext([.. general, .. positions], timeout.Token), "Text");
        return new MailPreview(subject.ReplaceLineEndings(" ").Replace('\t', ' ').Trim(), body);
    }

    private static string RenderLines(string line, KeyValuePair<string, object>[] general, ImmutableList<MailPosition> positions, CancellationToken cancellationToken)
    {
        string lines = string.Join(
            '\n',
            positions.Select(position => TemplateText.Render(line, CreateContext([.. general, .. position.Values.Select(Format)], cancellationToken), "Zeile je Position")));
        return lines.Length <= TemplateText.MaxLength ? lines : throw new TemplateTextException("Die Zeilen der Positionen sind zusammen zu lang.");
    }

    private static TemplateContext CreateContext(IEnumerable<KeyValuePair<string, object>> values, CancellationToken cancellationToken)
    {
        TemplateContext context = TemplateText.CreateContext(CreateObject(values), cancellationToken);

        // These functions would execute the input as a template.
        if(context.BuiltinObject["object"] is ScriptObject functions)
        {
            functions.Remove("eval");
            functions.Remove("eval_template");
        }

        return context;
    }

    private static ScriptObject CreateObject(IEnumerable<KeyValuePair<string, object>> values)
    {
        ScriptObject result = new(StringComparer.Ordinal);
        foreach((string name, object value) in values)
        {
            result[name] = value;
        }

        return result;
    }

    private static bool Fits(MailTemplate template, MailInput input)
    {
        bool hasPositions = template.PositionFields.IsEmpty
            ? input.Positions.IsEmpty
            : input.Positions.Count is >= 1 and <= MailTemplate.MaxPositions;
        return hasPositions
            && Fits(template.Fields, input.Values)
            && input.Positions.TrueForAll(position => Fits(template.PositionFields, position.Values));
    }

    // Placeholders are unique in a template, so equal counts and one value per field exclude additional ones.
    private static bool Fits(ImmutableList<MailField> fields, ImmutableList<MailValue> values)
        => fields.Count == values.Count
        && fields.TrueForAll(field => values.Find(value => string.Equals(value.Placeholder, field.Placeholder, StringComparison.Ordinal)) is { } value
                                   && value.Kind == field.Kind
                                   && MailRules.CheckValue(field, value.Value) is null);

    private static KeyValuePair<string, object> Format(MailValue value)
    {
        if(string.IsNullOrWhiteSpace(value.Value))
        {
            return new KeyValuePair<string, object>(value.Placeholder, string.Empty);
        }

        string text = value.Kind switch
        {
            MailFieldKind.Number => decimal.Parse(value.Value, CultureInfo.InvariantCulture).ToString("0.##", German),
            MailFieldKind.Date => FormatDate(DateOnly.ParseExact(value.Value, MailRules.DateFormat, CultureInfo.InvariantCulture)),
            _ => value.Value,
        };
        return new KeyValuePair<string, object>(value.Placeholder, text);
    }

    private static string FormatDate(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    private static ErrorMessage CreateError(string message) => new(ErrorName, message);
}
