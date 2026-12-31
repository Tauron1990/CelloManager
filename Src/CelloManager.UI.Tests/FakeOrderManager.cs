// ReSharper disable All
using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Subjects;
using ColloManager.Services;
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

    /// <summary>The order that the server creates; other clients may place further ones at the same time.</summary>
    public PendingOrder PlacedOrder { get; } = PendingOrder.New([SpoolData.New("50", "Matt", 0, 5)], spool => spool.NeedAmount);

    public Task<Maybe<PendingOrder>> PlaceOrder()
    {
        if(RequestError is not null)
        {
            return Task.FromException<Maybe<PendingOrder>>(RequestError);
        }

        PlacedOrders++;
        return Task.FromResult<Maybe<PendingOrder>>(PlaceOrderResult ? PlacedOrder : Unit.Default);
    }

    /// <summary>The positions of every custom order that was placed.</summary>
    public List<ImmutableList<OrderPosition>> CustomOrders { get; } = [];

    /// <summary>Keeps custom orders open until the test finishes them.</summary>
    public TaskCompletionSource? CustomOrderGate { get; set; }

    /// <summary>The answer of the server to the question what is missing.</summary>
    public ImmutableList<OrderPosition> Missing { get; set; } = [];

    /// <summary>Keeps the answer about the missing positions open until the test finishes it.</summary>
    public TaskCompletionSource? MissingGate { get; set; }

    public async Task<PendingOrder> PlaceCustomOrder(ImmutableList<OrderPosition> positions)
    {
        if(CustomOrderGate is not null)
        {
            await CustomOrderGate.Task;
        }

        if(RequestError is not null)
        {
            throw RequestError;
        }

        CustomOrders.Add(positions);
        PendingOrder order = PendingOrder.New(
            positions.Select(position => SpoolData.New(position.Name, position.Category, position.Amount, SpoolAmount.NotSet)),
            spool => spool.Amount);
        Pending.AddOrUpdate(order);
        return order;
    }

    public async Task<ImmutableList<OrderPosition>> GetMissingPositions()
    {
        if(MissingGate is not null)
        {
            await MissingGate.Task;
        }

        return RequestError is not null ? throw RequestError : Missing;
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
