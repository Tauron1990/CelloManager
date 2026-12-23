using System.Reactive.Disposables;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Hosting.Client.Core;

[Disposable]
public sealed partial class EventApi : IEventApi
{
    [Dispose]
    private readonly CompositeDisposable _subscriptions = new();
    private readonly IntermediateCache<ReadySpoolModel, EntityId> _readySpools = new();
    private readonly IntermediateCache<SpoolCategory, SpoolCategory> _knowenCategorys = new();
    private readonly IntermediateCache<PendingOrder, EntityId> _pendingOrders = new();
    
    public EventApi(IEventApiConnection connection)
    {
        SpoolAmount = ConnectSimple(connection.SpoolAmount);
        CompledPrice = ConnectSimple(connection.CompledPrice);
        CanOrder = ConnectSimple(connection.CanOrder);
        
        ConnectComplex(connection.CurrentSpools, _readySpools);
        ConnectComplex(connection.KnownCategorys, _knowenCategorys);
        ConnectComplex(connection.PendingOrders, _pendingOrders);
    }

    private IObservable<TType> ConnectSimple<TType>(IObservable<TType> observable)
        => observable.Replay(1).AutoConnect(0, d => _subscriptions.Add(d));

    private void ConnectComplex<TData, TId>(IObservable<Change<TData, TId>[]> observable, IntermediateCache<TData, TId> cache) 
        where TId : notnull 
        where TData : notnull
    {
        observable
           .Select(changes => new ChangeSet<TData, TId>(changes))
           .Subscribe(s => cache.Edit(e => e.Clone(s)))
           .DisposeWith(_subscriptions);
    }
    
    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools => _readySpools.Connect();

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys => _knowenCategorys.Connect();

    public IObservable<SpoolAmount> SpoolAmount { get; }

    public IObservable<SpoolPrice> CompledPrice { get; }

    public IObservable<bool> CanOrder { get; }

    public IObservable<IChangeSet<PendingOrder, EntityId>> PendingOrders => _pendingOrders.Connect();
}