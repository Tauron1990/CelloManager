using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;

namespace ColloManager.Services.Logic.Mails;

/// <summary>
///     The rules for templates and input, shared by the forms and the server. Each check returns the reason for the user, or
///     null if the value is valid.
/// </summary>
public static partial class MailRules
{
    public const int MaxNameLength = 100;

    public const int MaxSubjectLength = 200;

    public const int MaxLabelLength = 100;

    public const int MaxPlaceholderLength = 50;

    public const int MaxOptions = 50;

    public const int MaxLineLength = 200;

    public const int MaxMultilineLength = 2000;

    public const int MaxNumber = 999_999;

    public const int MaxPositionLineLength = 500;

    public const int MaxTextLength = 10_000;

    public const string DuplicatePlaceholder = "Den Platzhalter gibt es schon.";

    public const string DateFormat = "yyyy-MM-dd";

    public const string DatePlaceholder = "datum";

    public const string PositionsPlaceholder = "positionen";

    public const string PositionListPlaceholder = "positionsliste";

    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    // The keywords of Scriban have another meaning than a variable, at least at some places.
    private static readonly FrozenSet<string> ReservedNames = FrozenSet.Create(
        StringComparer.Ordinal,
        DatePlaceholder, PositionsPlaceholder, PositionListPlaceholder,
        "if", "else", "case", "when", "func", "with", "wrap", "do", "end", "for", "in", "ret", "while", "break", "continue",
        "readonly", "import", "capture", "tablerow", "this", "null", "true", "false");

    public static string? CheckName(string? name) => CheckLine(name, "Bitte einen Namen eingeben.", MaxNameLength);

    public static string? CheckSubject(string? subject) => CheckLine(subject, "Bitte einen Betreff eingeben.", MaxSubjectLength);

    public static string? CheckLabel(string? label) => CheckLine(label, "Bitte eine Bezeichnung eingeben.", MaxLabelLength);

    public static string? CheckRecipient(string? recipient)
        // The comparison excludes display names; the server checks the address again.
        => string.IsNullOrEmpty(recipient)
        || MailAddress.TryCreate(recipient, out MailAddress? address) && string.Equals(address.Address, recipient, StringComparison.OrdinalIgnoreCase)
            ? null
            : "Bitte genau eine E-Mail-Adresse eingeben oder das Feld leer lassen.";

    public static string? CheckPlaceholder(string? placeholder)
    {
        if(string.IsNullOrEmpty(placeholder))
        {
            return "Bitte einen Platzhalter eingeben.";
        }

        if(placeholder.Length > MaxPlaceholderLength || !PlaceholderPattern().IsMatch(placeholder))
        {
            return $"Erlaubt sind Kleinbuchstaben von a bis z, Ziffern und Unterstriche, am Anfang ein Buchstabe, höchstens {MaxPlaceholderLength} Zeichen.";
        }

        return ReservedNames.Contains(placeholder) ? $"„{placeholder}“ hat in den Texten schon eine andere Bedeutung." : null;
    }

    public static string? CheckOptions(MailFieldKind kind, ImmutableList<string> options)
    {
        if(kind != MailFieldKind.Choice)
        {
            return options.IsEmpty ? null : "Nur eine Auswahl hat Einträge.";
        }

        if(options.IsEmpty)
        {
            return "Bitte mindestens einen Eintrag eingeben.";
        }

        if(options.Count > MaxOptions)
        {
            return $"Es sind höchstens {MaxOptions} Einträge erlaubt.";
        }

        if(options.Distinct(StringComparer.Ordinal).Count() < options.Count)
        {
            return "Jeder Eintrag darf nur einmal vorkommen.";
        }

        return options.Select(option => CheckLine(option, "Ein Eintrag darf nicht leer sein.", MaxLineLength))
                      .FirstOrDefault(problem => problem is not null);
    }

    public static string? CheckDefault(MailField field)
    {
        if(string.IsNullOrEmpty(field.DefaultValue))
        {
            return null;
        }

        return field.Kind switch
        {
            MailFieldKind.Date => string.Equals(field.DefaultValue, MailField.Today, StringComparison.Ordinal) ? null : "Als Vorgabe ist nur „heute“ möglich.",
            MailFieldKind.Choice => field.Options.Contains(field.DefaultValue) ? null : "Die Vorgabe muss einer der Einträge sein.",
            _ => CheckValue(field, field.DefaultValue),
        };
    }

    public static string? CheckPositionLine(string? line, bool hasPositionFields)
    {
        if(hasPositionFields)
        {
            return CheckLine(line, "Bitte die Zeile je Position eingeben.", MaxPositionLineLength);
        }

        return string.IsNullOrEmpty(line) ? null : "Ohne Felder je Position gibt es keine Zeile je Position.";
    }

    public static string? CheckText(string? text, bool hasPositionFields)
    {
        if(string.IsNullOrWhiteSpace(text))
        {
            return "Bitte einen Text eingeben.";
        }

        return CheckCharacters(text, MaxTextLength)
            ?? (hasPositionFields && !UsesPositions(text)
                ? $"Der Text muss „{PositionsPlaceholder}“ oder „{PositionListPlaceholder}“ als Platzhalter enthalten."
                : null);
    }

    /// <summary>Checks the value of a <see cref="MailValue" /> for the field.</summary>
    public static string? CheckValue(MailField field, string value)
    {
        if(field.Kind == MailFieldKind.YesNo)
        {
            return value is MailField.Yes or MailField.No ? null : "Bitte Ja oder Nein wählen.";
        }

        if(string.IsNullOrWhiteSpace(value))
        {
            return field.IsRequired ? "Bitte ausfüllen." : null;
        }

        return field.Kind switch
        {
            MailFieldKind.Text => CheckSingleLine(value, MaxLineLength),
            MailFieldKind.MultilineText => CheckCharacters(value, MaxMultilineLength),
            MailFieldKind.Number => IsNumber(value)
                ? null
                : $"Erlaubt sind Zahlen von 0 bis {MaxNumber.ToString("N0", German)} mit höchstens zwei Nachkommastellen.",
            MailFieldKind.Choice => field.Options.Contains(value) ? null : "Bitte einen Eintrag der Liste wählen.",
            MailFieldKind.Date => IsDate(value) ? null : "Bitte ein gültiges Datum eingeben.",
            _ => "Die Art ist unbekannt.",
        };
    }

    /// <summary>Derives a placeholder from the label. It may still be invalid, for example if the label has no letters or is reserved.</summary>
    public static string SuggestPlaceholder(string? label)
    {
        string text = (label ?? string.Empty).Normalize(NormalizationForm.FormC).ToLowerInvariant()
                                             .Replace("ä", "ae", StringComparison.Ordinal)
                                             .Replace("ö", "oe", StringComparison.Ordinal)
                                             .Replace("ü", "ue", StringComparison.Ordinal)
                                             .Replace("ß", "ss", StringComparison.Ordinal)
                                             .Normalize(NormalizationForm.FormD);
        text = ForbiddenCharacters().Replace(CombiningMarks().Replace(text, string.Empty), "_").TrimStart('_', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        return text[..Math.Min(text.Length, MaxPlaceholderLength)].TrimEnd('_');
    }

    private static string? CheckLine(string? text, string missing, int limit)
        => string.IsNullOrWhiteSpace(text) ? missing : CheckSingleLine(text, limit);

    private static string? CheckSingleLine(string text, int limit)
        => text.AsSpan().ContainsAny('\r', '\n') ? "Es ist nur eine Zeile erlaubt." : CheckCharacters(text, limit);

    private static string? CheckCharacters(string text, int limit)
    {
        if(text.Length > limit)
        {
            return $"Es sind höchstens {limit.ToString("N0", German)} Zeichen erlaubt.";
        }

        return text.Any(character => char.IsControl(character) && character is not ('\t' or '\r' or '\n'))
            ? "Der Text enthält unzulässige Steuerzeichen."
            : null;
    }

    private static bool IsNumber(string value)
        => decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number)
        && number is >= 0 and <= MaxNumber
        && decimal.Round(number, 2) == number;

    private static bool IsDate(string value) => DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    // A mention outside of the braces is plain text and would silently lose the positions.
    private static bool UsesPositions(string text)
        => text.Split("{{").Skip(1).Any(part => PositionsPattern().IsMatch(part.Split("}}")[0]));

    [GeneratedRegex(@"^[a-z][a-z0-9_]*\z", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, 1000)]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex ForbiddenCharacters();

    [GeneratedRegex(@"\p{Mn}", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex CombiningMarks();

    [GeneratedRegex(@"\b(positionen|positionsliste)\b", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, 1000)]
    private static partial Regex PositionsPattern();
}
