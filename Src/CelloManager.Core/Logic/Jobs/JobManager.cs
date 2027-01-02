using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Checks the input. Numbers, names, customers and labels are never logged.</summary>
public sealed class JobManager(
    SpoolRepository repository,
    JobRetentionStore retentionStore,
    JobFinishingStore finishingStore,
    JobConsumptionStore consumptionStore,
    TimeProvider timeProvider,
    ILogger<JobManager> logger) : IJobManager
{
    public IObservable<JobList> Jobs => repository.Jobs.Jobs;

    public IObservable<JobRetention> Retention => retentionStore.Retention;

    public IObservable<FinishingList> Finishing => finishingStore.Finishing;

    public IObservable<ConsumptionSettings> Consumption => consumptionStore.Consumption;

    public Task<JobResult> Create(SaveJobRequest request) => Save(request, repository.Jobs.Create);

    public Task<JobResult> Update(SaveJobRequest request) => Save(request, repository.Jobs.Update);

    public async Task<JobResult> CompletePart(EntityId job, EntityId part)
    {
        JobResult result = await repository.Jobs.CompletePart(job, part).ConfigureAwait(false);
        logger.LogInformation(new EventId(16001, "JobPartCompleted"), "Completing the part {PartId} of the job {JobId}: {Outcome}", part, job, result.Outcome);
        return result;
    }

    public async Task<JobResult> ReopenPart(EntityId job, EntityId part)
    {
        JobResult result = await repository.Jobs.ReopenPart(job, part).ConfigureAwait(false);
        logger.LogInformation(new EventId(16002, "JobPartReopened"), "Reopening the part {PartId} of the job {JobId}: {Outcome}", part, job, result.Outcome);
        return result;
    }

    public async Task<bool> Delete(EntityId job)
    {
        if(!await repository.Jobs.Delete(job).ConfigureAwait(false))
        {
            return false;
        }

        logger.LogInformation(new EventId(16003, "JobDeleted"), "The job {JobId} was deleted", job);
        return true;
    }

    public Task<CompletedJobs> GetCompleted(int count) => repository.Jobs.GetCompleted(Math.Clamp(count, 1, int.MaxValue - 1));

    public async Task<ErrorMessage?> SaveRetention(JobRetention retention)
    {
        if(retention.FindProblem() is { } problem)
        {
            LogRejection(problem);
            return new ErrorMessage("Aufbewahrung von Aufträgen", problem);
        }

        await retentionStore.Save(retention).ConfigureAwait(false);
        return null;
    }

    public async Task<ErrorMessage?> SaveFinishing(FinishingList list)
    {
        if(!list.IsComplete())
        {
            return RejectFinishing("Die Liste ist unvollständig.");
        }

        FinishingList normalized = list.Normalize();
        if(normalized.FindProblem() is { } problem)
        {
            return RejectFinishing(problem);
        }

        await finishingStore.Save(normalized).ConfigureAwait(false);
        return null;
    }

    public async Task<ErrorMessage?> SaveConsumption(ConsumptionSettings settings)
    {
        if(settings.FindProblem() is { } problem)
        {
            LogRejection(problem);
            return new ErrorMessage("Verbrauch der Aufträge", problem);
        }

        await consumptionStore.Save(settings).ConfigureAwait(false);
        return null;
    }

    public async Task<int> CountExpiring(JobRetention retention)
    {
        if(retention.FindProblem() is not null)
        {
            return 0;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        JobRetention? stored = await retentionStore.GetStored().ConfigureAwait(false);
        return await repository.Jobs
                               .CountCompleted(completed => retention.IsExpired(completed, now) && stored?.IsExpired(completed, now) != true)
                               .ConfigureAwait(false);
    }

    private async Task<JobResult> Save(SaveJobRequest request, Func<Job, IReadOnlyCollection<EntityId>, Task<JobResult>> store)
    {
        if(!request.IsComplete())
        {
            return Reject("Der Auftrag ist unvollständig.");
        }

        Job job = request.Job.Normalize();
        if(job.FindProblem() is { } problem)
        {
            return Reject(problem);
        }

        JobResult result = await store(job, request.BasedOn).ConfigureAwait(false);
        logger.LogInformation(new EventId(16000, "JobSaved"), "The job {JobId} with {PartCount} parts was saved: {Outcome}", job.Id, job.Parts.Count, result.Outcome);
        return result;
    }

    private JobResult Reject(string reason)
    {
        LogRejection(reason);
        return JobResult.Invalid(reason);
    }

    private ErrorMessage RejectFinishing(string reason)
    {
        LogRejection(reason);
        return new ErrorMessage("Weiterverarbeitung", reason);
    }

    private void LogRejection(string reason)
        => logger.LogDebug(new EventId(16004, "JobRejected"), "A job input was rejected: {Reason}", reason);
}
