namespace ColloManager.Services.Logic.Feedback;

/// <summary>
///     The rules for the input, shared by the forms and the server. Each check returns the reason for the user, or null if
///     the value is valid.
/// </summary>
public static class FeedbackRules
{
    public const int MaxTextLength = 4000;

    public const int MaxNameLength = 50;

    public const int MaxAnswerLength = 1000;

    public const int MaxMessages = 5;

    public const int MaxMessageLength = 200;

    public const int MaxAddressLength = 500;

    /// <summary>Limit of version, page title and browser.</summary>
    public const int MaxDetailLength = 100;

    public static string? CheckText(string? text) => throw new NotImplementedException();

    public static string? CheckName(string? name) => throw new NotImplementedException();

    public static string? CheckAnswer(string? answer) => throw new NotImplementedException();

    /// <summary>Cuts a text that is too long and marks the cut; the result never exceeds the limit.</summary>
    public static string Shorten(string text, int limit) => throw new NotImplementedException();
}
