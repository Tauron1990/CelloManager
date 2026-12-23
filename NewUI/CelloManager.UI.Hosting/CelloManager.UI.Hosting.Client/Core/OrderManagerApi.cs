using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class OrderManagerApi(IEventApi events, IOrderManagerApi orders) : IOrderManager
{
    public IObservable<bool> CanOrder => events.CanOrder;

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders => events.PendingOrders;

    public Task<PendingOrder> GetAll() => orders.GetAll();

    public Task<bool> PlaceOrder() => orders.PlaceOrder();

    public Task CompledOrder(PendingOrder order, bool skipApplying) => orders.CompledOrder(new CompledOrderRequest(order, skipApplying));
}