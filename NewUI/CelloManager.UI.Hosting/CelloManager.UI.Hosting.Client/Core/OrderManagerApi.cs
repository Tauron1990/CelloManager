using System.Collections.Immutable;
using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderManagerApi(IEventApi events, IOrderManagerApi orders) : IOrderManager
{
    public IObservable<bool> CanOrder => events.CanOrder;

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders => events.PendingOrders;

    public Task<PendingOrder> GetAll() => orders.GetAll();

    public Task<bool> PlaceOrder() => orders.PlaceOrder();

    public async Task<bool> CompledOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null)
    {
        if(delivered is not null)
        {
            throw new NotImplementedException();
        }

        try
        {
            await orders.CompledOrder(new CompledOrderRequest(order, skipApplying)).ConfigureAwait(false);
            return true;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }
}