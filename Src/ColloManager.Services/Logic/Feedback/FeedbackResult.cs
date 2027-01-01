namespace ColloManager.Services.Logic.Feedback;

/// <param name="Outcome">What happened. Everything except <see cref="FeedbackOutcome.Done" /> has changed nothing.</param>
/// <param name="Reason">Reason for the user, only for <see cref="FeedbackOutcome.Invalid" />.</param>
public sealed record FeedbackResult(FeedbackOutcome Outcome, string? Reason = null)
{
    public static FeedbackResult Done { get; } = new(FeedbackOutcome.Done);

    public static FeedbackResult NotFound { get; } = new(FeedbackOutcome.NotFound);

    public static FeedbackResult Forbidden { get; } = new(FeedbackOutcome.Forbidden);

    public static FeedbackResult Invalid(string reason) => new(FeedbackOutcome.Invalid, reason);
}
