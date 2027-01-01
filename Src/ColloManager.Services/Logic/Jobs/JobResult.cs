namespace ColloManager.Services.Logic.Jobs;

/// <param name="Outcome">What happened. Everything except <see cref="JobOutcome.Done" /> has changed nothing.</param>
/// <param name="Reason">Reason for the user, only for <see cref="JobOutcome.Invalid" />. Never contains input.</param>
/// <param name="IsCompleted">Whether the job is completed now, only for <see cref="JobOutcome.Done" />.</param>
public sealed record JobResult(JobOutcome Outcome, string? Reason = null, bool IsCompleted = false)
{
    public static JobResult NotFound { get; } = new(JobOutcome.NotFound);

    public static JobResult Changed { get; } = new(JobOutcome.Changed);

    public static JobResult AlreadyCompleted { get; } = new(JobOutcome.AlreadyCompleted);

    public static JobResult Done(bool isCompleted) => new(JobOutcome.Done, IsCompleted: isCompleted);

    public static JobResult Invalid(string reason) => new(JobOutcome.Invalid, reason);
}
