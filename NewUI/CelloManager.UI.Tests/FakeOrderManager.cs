using System.Collections.Immutable;
using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the orders in memory and records every request.</summary>
internal sealed class FakeOrderManager : IOrderManager, IDisposable
{
    public SourceCache<PendingOrder, EntityId> Pending { get; } = new(order => order.Id);

    public ReplaySubject<bool> CanPlaceOrder { get; } = new(1);

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>The answer of the server when an order is placed.</summary>
    public bool PlaceOrderResult { get; set; } = true;

    /// <summary>Keeps completions open until the test finishes them.</summary>
    public TaskCompletionSource? CompletionGate { get; set; }

    public int PlacedOrders { get; private set; }

    public List<CompledOrderRequest> Completed { get; } = [];

    public void Dispose()
    {
        Pending.Dispose();
        CanPlaceOrder.Dispose();
    }

    public IObservable<bool> CanOrder => CanPlaceOrder;

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders => Pending.Connect();

    public Task<PendingOrder> GetAll() => throw new NotSupportedException();

    public Task<bool> PlaceOrder()
    {
        if(RequestError is not null)
        {
            return Task.FromException<bool>(RequestError);
        }

        PlacedOrders++;
        return Task.FromResult(PlaceOrderResult);
    }

    public async Task<bool> CompledOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null)
    {
        if(CompletionGate is not null)
        {
            await CompletionGate.Task;
        }

        if(RequestError is not null)
        {
            throw RequestError;
        }

        if(!Pending.Lookup(order.Id).HasValue)
        {
            return false;
        }

        Completed.Add(new CompledOrderRequest(order, skipApplying, delivered));
        Pending.RemoveKey(order.Id);
        return true;
    }
}
