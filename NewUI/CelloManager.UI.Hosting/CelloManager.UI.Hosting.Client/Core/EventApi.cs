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
    
    public EventApi(IEventApiConnection connection)
    {
        SpoolAmount = connection.SpoolAmount.Replay(1).AutoConnect(0, d => _subscriptions.Add(d));
        CompledPrice = connection.CompledPrice.Replay(1).AutoConnect(0, d => _subscriptions.Add(d));
        
        connection.CurrentSpools
                  .Select(changes => new ChangeSet<ReadySpoolModel, EntityId>(changes))
                  .Subscribe(s => _readySpools.Edit(e => e.Clone(s)))
                  .DisposeWith(_subscriptions);
        connection.KnownCategorys
                  .Select(changes => new ChangeSet<SpoolCategory, SpoolCategory>(changes))
                  .Subscribe(s => _knowenCategorys.Edit(e => e.Clone(s)))
                  .DisposeWith(_subscriptions);
    }

    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools => _readySpools.Connect();

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys => _knowenCategorys.Connect();

    public IObservable<SpoolAmount> SpoolAmount { get; }

    public IObservable<SpoolPrice> CompledPrice { get; }
}