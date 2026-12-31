using System.Net;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class UpdateManagerApi(IEventApi events, IUpdateManagerApi api) : IUpdateManager
{
    public IObservable<UpdateStatus> Status => events.UpdateStatus;

    public Task Check() => api.Check();

    public async Task<ErrorMessage?> Install()
    {
        try
        {
            await api.Install().ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("Aktualisierung", e.Message);
        }
    }
}
