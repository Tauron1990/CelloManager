using ColloManager.Services.Data;
using DynamicData;

namespace ColloManager.Services.Logic.Foil.Orders;

public interface IOrderManager
{
    IObservable<bool> CanOrder { get; }
    IObservable<IChangeSet<PendingOrder, EntityId>> Orders { get; }
    Task<PendingOrder> GetAll();
    Task<bool> PlaceOrder();

    /// <summary>
    ///     Completes an order and returns false if the order does not exist, for example because it was already completed.
    /// </summary>
    Task<bool> CompledOrder(PendingOrder order, bool skipApplying);
}