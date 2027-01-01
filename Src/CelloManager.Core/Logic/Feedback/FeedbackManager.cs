using System.Runtime.CompilerServices;
using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>
///     Checks every change for the PC of the server. Unlike the other managers it is scoped, because the answer depends on
///     the caller: the request or the circuit. Texts, names and answers are never logged.
/// </summary>
public sealed class FeedbackManager(
    FeedbackRepository repository,
    FeedbackRetentionStore retentionStore,
    IFeedbackAccessSource accessSource,
    TimeProvider timeProvider,
    ILogger<FeedbackManager> logger) : IFeedbackManager
{
    private const string Title = "Rückmeldung";

    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries => repository.Entries;

    public IObservable<FeedbackRetention> Retention => retentionStore.Retention;

    public Task<FeedbackAccess> GetAccess() => accessSource.GetAccess();

    public async Task<ErrorMessage?> Submit(FeedbackSubmission submission)
    {
        string? problem = submission.IsComplete() ? submission.FindProblem() : "Die Rückmeldung ist unvollständig.";
        if(problem is not null)
        {
            LogRejection(problem);
            return new ErrorMessage(Title, problem);
        }

        if(await repository.Add(CreateEntry(submission)).ConfigureAwait(false))
        {
            logger.LogInformation(new EventId(13000, "FeedbackSubmitted"), "Feedback of the kind {Kind} was submitted", submission.Kind);
        }

        return null;
    }

    public async Task<FeedbackResult> Update(EntityId id, FeedbackState state, string? answer)
    {
        if(!await IsAllowed().ConfigureAwait(false))
        {
            return FeedbackResult.Forbidden;
        }

        if((Enum.IsDefined(state) ? FeedbackRules.CheckAnswer(answer) : "Der Stand ist unbekannt.") is { } problem)
        {
            return Reject(problem);
        }

        string? stored = string.IsNullOrWhiteSpace(answer) ? null : answer;
        if(!await repository.Change(id, entry => entry.Change(state, stored, timeProvider.GetUtcNow())).ConfigureAwait(false))
        {
            return FeedbackResult.NotFound;
        }

        logger.LogInformation(new EventId(13001, "FeedbackChanged"), "The feedback {FeedbackId} was changed to {State}", id, state);
        return FeedbackResult.Done;
    }

    public async Task<FeedbackResult> Delete(EntityId id)
    {
        if(!await IsAllowed().ConfigureAwait(false))
        {
            return FeedbackResult.Forbidden;
        }

        if(await repository.Remove(entry => entry.Id == id).ConfigureAwait(false) == 0)
        {
            return FeedbackResult.NotFound;
        }

        logger.LogInformation(new EventId(13002, "FeedbackDeleted"), "The feedback {FeedbackId} was deleted", id);
        return FeedbackResult.Done;
    }

    public async Task<FeedbackResult> SaveRetention(FeedbackRetention retention)
    {
        if(!await IsAllowed().ConfigureAwait(false))
        {
            return FeedbackResult.Forbidden;
        }

        if(retention.FindProblem() is { } problem)
        {
            return Reject(problem);
        }

        await retentionStore.Save(retention).ConfigureAwait(false);
        return FeedbackResult.Done;
    }

    public async Task<int> CountExpiring(FeedbackRetention retention)
    {
        if(retention.FindProblem() is not null)
        {
            return 0;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        FeedbackRetention? stored = await retentionStore.GetStored().ConfigureAwait(false);
        return repository.GetAll().Count(entry => retention.IsExpired(entry, now) && stored?.IsExpired(entry, now) != true);
    }

    private FeedbackEntry CreateEntry(FeedbackSubmission submission)
        => new(
            submission.Id,
            submission.Kind,
            submission.Text,
            string.IsNullOrWhiteSpace(submission.Name) ? null : submission.Name,
            timeProvider.GetUtcNow(),
            submission.Context,
            FeedbackState.New,
            Answer: null,
            Closed: null);

    private async Task<bool> IsAllowed([CallerMemberName] string operation = "")
    {
        FeedbackAccess access = await accessSource.GetAccess().ConfigureAwait(false);
        if(access == FeedbackAccess.ServerPc)
        {
            return true;
        }

        logger.LogWarning(
            new EventId(13003, "FeedbackChangeForbidden"),
            "A change of the feedback ({Operation}) was rejected, because it did not come from the PC of the server ({Access})",
            operation,
            access);
        return false;
    }

    private FeedbackResult Reject(string problem)
    {
        LogRejection(problem);
        return FeedbackResult.Invalid(problem);
    }

    private void LogRejection(string problem)
        => logger.LogDebug(new EventId(13004, "FeedbackRejected"), "Feedback input was rejected: {Problem}", problem);
}
