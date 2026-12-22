using ColloManager.Services.Data;
using ColloManager.Services.Logic;
using DynamicData;

namespace CelloManager.UI.Hosting.Client.Core;

public interface IEventApi
{
    IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools { get; }
    
    IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys { get; }
    
    IObservable<SpoolAmount> SpoolAmount { get; }
}