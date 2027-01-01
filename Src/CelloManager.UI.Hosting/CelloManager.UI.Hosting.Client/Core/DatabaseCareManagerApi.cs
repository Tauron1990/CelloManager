using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class DatabaseCareManagerApi(IEventApi events, IDatabaseCareManagerApi api) : IDatabaseCareManager
{
    public IObservable<DatabaseCareStatus> Status => events.DatabaseCare;

    public Task Measure() => api.Measure();

    public async Task<ErrorMessage?> Compact(EntityId runId)
    {
        try
        {
            await api.Compact(runId).ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("Datenbankpflege", e.Message);
        }
    }
}
