using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;

namespace CelloManager.UI.Hosting.Client.Core;

#pragma warning disable CS9113 // Used by the implementation
public sealed class JobManagerApi(IEventApi events, IJobManagerApi api) : IJobManager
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
