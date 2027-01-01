using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>One feedback as its card shows it.</summary>
public sealed record FeedbackModel(FeedbackEntry Entry, string Title, string TimeText, FeedbackDetailsModel Details)
{
    public EntityId Id => Entry.Id;

    public static FeedbackModel Create(FeedbackEntry entry, TimeZoneInfo timeZone)
        => new(
            entry,
            $"{FeedbackTexts.GetName(entry.Kind)} · {FeedbackTexts.GetName(entry.State)}",
            FeedbackTexts.FormatTime(entry.Time, timeZone),
            FeedbackDetailsModel.Create(entry.Context, entry.Time, timeZone));
}
