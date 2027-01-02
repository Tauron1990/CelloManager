using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IJobManagerApi
{
    [Post("/create")]
    Task<JobResult> Create([Body] SaveJobRequest request);

    [Put("/update")]
    Task<JobResult> Update([Body] SaveJobRequest request);

    [Put("/complete/{job}/{part}")]
    Task<JobResult> CompletePart(EntityId job, EntityId part);

    [Put("/reopen/{job}/{part}")]
    Task<JobResult> ReopenPart(EntityId job, EntityId part);

    [Delete("/delete/{job}")]
    Task Delete(EntityId job);

    [Get("/completed/{count}")]
    Task<CompletedJobs> GetCompleted(int count);

    [Get("/expiring/{months}")]
    Task<int> CountExpiring(int months);

    [Put("/retention")]
    Task SaveRetention([Body] JobRetention retention);

    [Put("/finishing")]
    Task SaveFinishing([Body] FinishingList list);

    [Put("/consumption")]
    Task SaveConsumption([Body] ConsumptionSettings settings);
}
