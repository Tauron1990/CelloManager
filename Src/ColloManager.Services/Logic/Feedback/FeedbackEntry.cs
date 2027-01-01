using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Feedback;

/// <param name="Id">Identifies the feedback.</param>
/// <param name="Kind">Kind of the feedback.</param>
/// <param name="Text">Text exactly as entered.</param>
/// <param name="Name">Name of the sender, or null.</param>
/// <param name="Time">Time of arrival on the server in UTC.</param>
/// <param name="Context">Technical details.</param>
/// <param name="State">Current state.</param>
/// <param name="Answer">Answer to the sender, or null.</param>
/// <param name="Closed">Time in UTC at which the feedback was closed; null while it is open.</param>
public sealed record FeedbackEntry(
    EntityId Id,
    FeedbackKind Kind,
    string Text,
    string? Name,
    DateTimeOffset Time,
    FeedbackContext Context,
    FeedbackState State,
    string? Answer,
    DateTimeOffset? Closed) : IHasId
{
    public bool IsOpen => IsOpenState(State);

    /// <summary>Only closing an open feedback starts the retention time; a new answer or another closed state does not.</summary>
    public FeedbackEntry Change(FeedbackState state, string? answer, DateTimeOffset now)
        => this with { State = state, Answer = answer, Closed = IsOpenState(state) ? null : Closed ?? now };

    private static bool IsOpenState(FeedbackState state) => state is FeedbackState.New or FeedbackState.Accepted;
}
