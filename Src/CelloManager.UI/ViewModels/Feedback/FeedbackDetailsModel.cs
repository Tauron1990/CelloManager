using System.Collections.Immutable;
using ColloManager.Services.Logic.Feedback;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>The technical details as they are shown.</summary>
public sealed record FeedbackDetailsModel(string TimeText, string Version, string Page, string Browser, ImmutableList<string> Messages)
{
    public static FeedbackDetailsModel Create(FeedbackContext context, DateTimeOffset time, TimeZoneInfo timeZone, string? timeText = null)
        => new(
            timeText ?? FeedbackTexts.FormatTime(time, timeZone),
            context.Version,
            context.PageTitle.Length == 0 ? context.Address : $"{context.PageTitle} ({context.Address})",
            context.Browser,
            FeedbackTexts.FormatMessages(context, time, timeZone));
}
