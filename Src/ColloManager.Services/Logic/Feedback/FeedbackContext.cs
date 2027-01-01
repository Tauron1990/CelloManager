using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Feedback;

/// <summary>The technical details that are sent along.</summary>
/// <param name="Version">Version of the user interface.</param>
/// <param name="PageTitle">Title of the page on which the form was opened.</param>
/// <param name="Address">Address of this page, beginning with a slash and without the name of the server.</param>
/// <param name="Browser">Browser and operating system.</param>
/// <param name="Messages">The latest messages of browser and server, the newest first.</param>
public sealed record FeedbackContext(string Version, string PageTitle, string Address, string Browser, ImmutableList<FeedbackMessage> Messages)
{
    /// <summary>False if something is missing or longer than the form ever sends it. Properties missing in the JSON are null in spite of their type.</summary>
    public bool IsComplete()
        => IsWithin(Version, FeedbackRules.MaxDetailLength)
        && IsWithin(PageTitle, FeedbackRules.MaxDetailLength)
        && IsWithin(Address, FeedbackRules.MaxAddressLength)
        && IsWithin(Browser, FeedbackRules.MaxDetailLength)
        && Messages is { Count: <= FeedbackRules.MaxMessages }
        && Messages.TrueForAll(message => message is not null && Enum.IsDefined(message.Severity) && IsWithin(message.Text, FeedbackRules.MaxMessageLength));

    private static bool IsWithin(string? text, int limit) => text is not null && text.Length <= limit;
}
