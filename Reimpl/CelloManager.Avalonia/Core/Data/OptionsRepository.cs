using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Threading.Tasks;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using DynamicData;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.Core.Data;

[Disposable]
public sealed partial class OptionsRepository(ErrorDispatcher errorDispatcher, DataOperationManager manager)
{
    private readonly SourceCache<OptionEntry, EntityId> _options = new(ent => ent.Id);
    
    [Dispose]
    private IDisposable _subscription = Disposable.Empty;
    
    public IObservable<IChangeSet<OptionEntry, EntityId>> OptionChanges => _options.Connect();

    public async Task Init()
    {
        _options.AddOrUpdate(await manager.Query(db => db.Options, q => q.Select(ent => ent.FromDatabase())).ConfigureAwait(false));
        
        _subscription = manager.CreateSavePipeLine(errorDispatcher, _options, sdb => sdb.Options, data => data.ToDatabase());
    }
    
    public void AddOrUpdate<TOption>(string key, TOption value) => _options.AddOrUpdate(OptionEntry.Serialize(key, value));
}