using System.Net;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderLevelManagerApi(IEventApi events, IOrderLevelManagerApi api) : IOrderLevelManager
{
    public IObservable<OrderLevelSettings> Settings => events.OrderLevelSettings;

    public async Task<ErrorMessage?> SaveSettings(OrderLevelSettings settings)
    {
        try
        {
            await api.SaveSettings(settings).ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("Bestellstufen", e.Message);
        }
    }
}
