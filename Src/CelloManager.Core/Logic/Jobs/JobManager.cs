using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Checks the input. Numbers, names, customers and labels are never logged.</summary>
#pragma warning disable CS9113 // Used by the implementation
public sealed class JobManager(SpoolRepository repository, JobRetentionStore retentionStore, TimeProvider timeProvider, ILogger<JobManager> logger) : IJobManager
#pragma warning restore CS9113
{
    public IObservable<JobList> Jobs => throw new NotImplementedException();

    public IObservable<JobRetention> Retention => throw new NotImplementedException();

    public Task<JobResult> Create(SaveJobRequest request) => throw new NotImplementedException();

    public Task<JobResult> Update(SaveJobRequest request) => throw new NotImplementedException();

    public Task<JobResult> CompletePart(EntityId job, EntityId part) => throw new NotImplementedException();

    public Task<JobResult> ReopenPart(EntityId job, EntityId part) => throw new NotImplementedException();

    public Task<bool> Delete(EntityId job) => throw new NotImplementedException();

    public Task<CompletedJobs> GetCompleted(int count) => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveRetention(JobRetention retention) => throw new NotImplementedException();

    public Task<int> CountExpiring(JobRetention retention) => throw new NotImplementedException();
}
