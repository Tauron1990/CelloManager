using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderMailManagerApi(IEventApi events, IOrderMailManagerApi api) : IOrderMailManager
{
    public IObservable<OrderMailSettings> Settings => events.OrderMailSettings;

    public async Task<ErrorMessage?> SaveSettings(OrderMailSettings settings)
    {
        try
        {
            await api.SaveSettings(settings).ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    public async Task<OrderMailResult> CreateMail(EntityId orderId)
    {
        try
        {
            return await api.CreateMail(orderId).ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    private static async Task<ErrorMessage> ReadError(ApiException error)
        => await error.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("Bestell-E-Mail", error.Message);
}
