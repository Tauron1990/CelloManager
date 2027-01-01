using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>
///     The rules for templates and input, shared by the forms and the server. Each check returns the reason for the user, or
///     null if the value is valid.
/// </summary>
public static class MailRules
{
    public static string? CheckName(string? name) => throw new NotImplementedException();

    public static string? CheckSubject(string? subject) => throw new NotImplementedException();

    public static string? CheckLabel(string? label) => throw new NotImplementedException();

    public static string? CheckRecipient(string? recipient) => throw new NotImplementedException();

    public static string? CheckPlaceholder(string? placeholder) => throw new NotImplementedException();

    public static string? CheckOptions(MailFieldKind kind, ImmutableList<string> options) => throw new NotImplementedException();

    public static string? CheckDefault(MailField field) => throw new NotImplementedException();

    public static string? CheckPositionLine(string? line, bool hasPositionFields) => throw new NotImplementedException();

    public static string? CheckText(string? text, bool hasPositionFields) => throw new NotImplementedException();

    /// <summary>Checks the value of a <see cref="MailValue" /> for the field.</summary>
    public static string? CheckValue(MailField field, string value) => throw new NotImplementedException();

    /// <summary>Derives a placeholder from the label. It may still be invalid, for example if the label has no letters or is reserved.</summary>
    public static string SuggestPlaceholder(string? label) => throw new NotImplementedException();
}
