namespace ColloManager.Services.Logic.Jobs;

/// <param name="Outcome">What happened. Everything except <see cref="JobOutcome.Done" /> has changed nothing.</param>
/// <param name="Reason">Reason for the user, only for <see cref="JobOutcome.Invalid" />. Never contains input.</param>
/// <param name="IsCompleted">Whether the job is completed now, only for <see cref="JobOutcome.Done" />.</param>
public sealed record JobResult(JobOutcome Outcome, string? Reason = null, bool IsCompleted = false)
{
    public static JobResult NotFound => throw new NotImplementedException();

    public static JobResult Changed => throw new NotImplementedException();

    public static JobResult AlreadyCompleted => throw new NotImplementedException();

    public static JobResult Done(bool isCompleted) => throw new NotImplementedException();

    public static JobResult Invalid(string reason) => throw new NotImplementedException();
}
