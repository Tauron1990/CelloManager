using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>A field of a mail template.</summary>
/// <param name="Label">The name shown to the user.</param>
/// <param name="Placeholder">The name in the texts of the template.</param>
/// <param name="Kind">Decides about input, validation and format.</param>
/// <param name="IsRequired">Without effect for <see cref="MailFieldKind.YesNo" />.</param>
/// <param name="DefaultValue">Empty without a default. A value in the format of <see cref="MailValue" />, but <see cref="Today" /> for a date.</param>
/// <param name="Options">The entries of a <see cref="MailFieldKind.Choice" />, otherwise empty.</param>
public sealed record MailField(string Label, string Placeholder, MailFieldKind Kind, bool IsRequired, string DefaultValue, ImmutableList<string> Options)
{
    /// <summary>The only default value of a date.</summary>
    public const string Today = "today";

    public const string Yes = "Ja";

    public const string No = "Nein";

    /// <summary>False if a property was missing in the JSON, which makes it null in spite of its type.</summary>
    public bool IsComplete()
        => Label is not null && Placeholder is not null && DefaultValue is not null && Options is not null && Options.TrueForAll(option => option is not null);

    /// <summary>Returns the reason for the user why the field must not be used, or null if it is valid. Duplicate placeholders are found by the template.</summary>
    public string? FindProblem()
        => MailRules.CheckLabel(Label)
        ?? MailRules.CheckPlaceholder(Placeholder)
        ?? (Enum.IsDefined(Kind) ? null : "Die Art ist unbekannt.")
        ?? MailRules.CheckOptions(Kind, Options)
        ?? MailRules.CheckDefault(this);

    // The generated equality would compare only the references of the lists.
    public bool Equals(MailField? other)
        => other is not null
        && string.Equals(Label, other.Label, StringComparison.Ordinal)
        && string.Equals(Placeholder, other.Placeholder, StringComparison.Ordinal)
        && Kind == other.Kind
        && IsRequired == other.IsRequired
        && string.Equals(DefaultValue, other.DefaultValue, StringComparison.Ordinal)
        && Options.SequenceEqual(other.Options, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Label, Placeholder, Kind, IsRequired, DefaultValue, Options.Count);
}
