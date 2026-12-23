using ColloManager.Services.Data;
using DynamicData;

namespace ColloManager.Services.Logic.Foil.Orders;

public interface IOrderManager
{
    IObservable<bool> CanOrder { get; }
    IObservable<IChangeSet<PendingOrder, EntityId>> Orders { get; }
    PendingOrder GetAll();
    bool PlaceOrder();
    void CompledOrder(PendingOrder order, bool skipApplying);
}