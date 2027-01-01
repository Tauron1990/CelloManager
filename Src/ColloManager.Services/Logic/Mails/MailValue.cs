namespace ColloManager.Services.Logic.Mails;

/// <summary>The input of one field.</summary>
/// <param name="Placeholder">The placeholder of the field.</param>
/// <param name="Kind">The kind that the field had in the form, so that a later change of the template is noticed.</param>
/// <param name="Value">
///     Empty without input. A number with a point as decimal separator, a date as yyyy-MM-dd, <see cref="MailField.Yes" /> or
///     <see cref="MailField.No" />, otherwise the text.
/// </param>
public sealed record MailValue(string Placeholder, MailFieldKind Kind, string Value);
