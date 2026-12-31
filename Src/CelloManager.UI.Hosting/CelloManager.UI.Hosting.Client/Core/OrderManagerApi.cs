using System.Collections.Immutable;
using System.Net;
using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderManagerApi(IEventApi events, IOrderManagerApi orders) : IOrderManager
{
    public IObservable<bool> CanOrder => events.CanOrder;

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders => events.PendingOrders;

    public async Task<Maybe<PendingOrder>> PlaceOrder()
    {
        PendingOrder? order = await orders.PlaceOrder().ConfigureAwait(false);
        if(order is null)
        {
            return Unit.Default;
        }

        return order;
    }

    public Task<PendingOrder> PlaceCustomOrder(ImmutableList<OrderPosition> positions)
        => orders.PlaceCustomOrder(new PlaceCustomOrderRequest(positions));

    public Task<ImmutableList<OrderPosition>> GetMissingPositions() => orders.GetMissingPositions();

    public async Task<bool> CompledOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null)
    {
        try
        {
            await orders.CompledOrder(new CompledOrderRequest(order, skipApplying, delivered)).ConfigureAwait(false);
            return true;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }
}