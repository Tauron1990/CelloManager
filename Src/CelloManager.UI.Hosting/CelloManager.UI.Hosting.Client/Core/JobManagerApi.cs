using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class JobManagerApi(IEventApi events, IJobManagerApi api) : IJobManager
{
    public IObservable<JobList> Jobs => events.Jobs;

    public IObservable<JobRetention> Retention => events.JobRetention;

    public IObservable<FinishingList> Finishing => events.JobFinishing;

    public IObservable<ConsumptionSettings> Consumption => throw new NotImplementedException();

    public Task<JobResult> Create(SaveJobRequest request) => Send(() => api.Create(request));

    public Task<JobResult> Update(SaveJobRequest request) => Send(() => api.Update(request));

    public Task<JobResult> CompletePart(EntityId job, EntityId part) => Send(() => api.CompletePart(job, part));

    public Task<JobResult> ReopenPart(EntityId job, EntityId part) => Send(() => api.ReopenPart(job, part));

    public async Task<bool> Delete(EntityId job)
    {
        try
        {
            await api.Delete(job).ConfigureAwait(false);
            return true;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public Task<CompletedJobs> GetCompleted(int count) => api.GetCompleted(count);

    public Task<ErrorMessage?> SaveRetention(JobRetention retention) => SendSetting(() => api.SaveRetention(retention));

    public Task<ErrorMessage?> SaveFinishing(FinishingList list) => SendSetting(() => api.SaveFinishing(list));

    public Task<ErrorMessage?> SaveConsumption(ConsumptionSettings settings) => throw new NotImplementedException();

    public Task<int> CountExpiring(JobRetention retention) => api.CountExpiring(retention.Months);

    private static async Task<JobResult> Send(Func<Task<JobResult>> change)
    {
        try
        {
            return await change().ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return JobResult.NotFound;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.Conflict)
        {
            return await ReadConflict(e).ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return JobResult.Invalid((await ReadError(e).ConfigureAwait(false)).Message);
        }
    }

    private static async Task<ErrorMessage?> SendSetting(Func<Task> save)
    {
        try
        {
            await save().ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    private static async Task<JobResult> ReadConflict(ApiException error)
    {
        try
        {
            if(await error.GetContentAsAsync<JobResult>().ConfigureAwait(false) is { } result)
            {
                return result;
            }
        }
        catch (Exception)
        {
            // An unreadable response still says that the stored state differs.
        }

        return JobResult.Changed;
    }

    private static async Task<ErrorMessage> ReadError(ApiException error)
    {
        try
        {
            if(await error.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) is { } message)
            {
                return message;
            }
        }
        catch (Exception)
        {
            // An unreadable response leaves only the message of the exception.
        }

        return new ErrorMessage("Auftrag", error.Message);
    }
}
