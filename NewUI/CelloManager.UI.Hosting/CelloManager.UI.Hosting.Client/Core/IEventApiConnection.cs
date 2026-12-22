using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic;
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
}