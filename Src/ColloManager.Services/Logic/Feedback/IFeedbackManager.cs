using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;

namespace ColloManager.Services.Logic.Feedback;

/// <summary>
///     Everybody may read and submit. All other changes are only possible on the PC of the server; the server checks this
///     with every change, whatever <see cref="GetAccess" /> has returned before.
/// </summary>
public interface IFeedbackManager
{
    IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries { get; }

    /// <summary>The current retention time, or the default one while nothing valid is stored.</summary>
    IObservable<FeedbackRetention> Retention { get; }

    /// <summary>Returns what the caller may do. It depends on the connection and can differ in every browser.</summary>
    Task<FeedbackAccess> GetAccess();

    /// <summary>Checks and stores a new feedback. Returns the reason if it is invalid. Repeating the same submission changes nothing.</summary>
    Task<ErrorMessage?> Submit(FeedbackSubmission submission);

    /// <summary>Changes state and answer; an empty answer removes it.</summary>
    Task<FeedbackResult> Update(EntityId id, FeedbackState state, string? answer);

    Task<FeedbackResult> Delete(EntityId id);

    Task<FeedbackResult> SaveRetention(FeedbackRetention retention);

    /// <summary>Counts the feedback that would expire with the given retention time, but not with the stored one.</summary>
    Task<int> CountExpiring(FeedbackRetention retention);
}
