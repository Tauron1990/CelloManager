using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Observables.Sse;

namespace CelloManager.UI.Hosting.Client.Core;

[Sse]
public interface IEventApiConnection
{
    [SseEvent(SsEventNames.CurrentSpools)]
    IObservable<Change<ReadySpoolModel, EntityId>[]> CurrentSpools { get; }
    
    [SseEvent(SsEventNames.KnownSpools)]
    IObservable<Change<SpoolCategory, SpoolCategory>[]> KnownCategorys { get; }
    
    [SseEvent(SsEventNames.SpoolAmount)]
    IObservable<SpoolAmount> SpoolAmount { get; }
    
    [SseEvent(SsEventNames.CompledPrice)]
    IObservable<SpoolPrice> CompledPrice { get; }
    
    [SseEvent(SsEventNames.CanOrder)]
    IObservable<bool> CanOrder { get; }
    
    [SseEvent(SsEventNames.Orders)]
    IObservable<Change<PendingOrder, EntityId>[]> PendingOrders { get; }
}