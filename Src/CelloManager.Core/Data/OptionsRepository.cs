using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Data;

public sealed class OptionsRepository([FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher, DataOperationManager manager)
{
    private readonly IOperatorProvider<OptionEntry> _operations =
        manager.CreateOperations<OptionEntry, OptionEntryDb>(
            errorDispatcher,
            sdb => sdb.Options,
            data => new OptionEntryDb
                    {
                        Id = data.Id.Value.ToString("D"),
                        Value = data.Value,
                        VerifyData = data.VerifyData,
                    });

    // Two first writes of the same option would otherwise both insert it.
    private readonly SemaphoreSlim _mutationGate = new(1, 1);

    private readonly SourceCache<OptionEntry, EntityId> _options = new(ent => ent.Id);

    public IObservable<IChangeSet<OptionEntry, EntityId>> OptionChanges => _options.Connect();

    /// <summary>Starts with the current state of the option, which has no value while nothing is stored.</summary>
    public IObservable<Optional<OptionEntry>> Watch(string key)
    {
        EntityId id = OptionEntry.CreateId(key);
        return _options.Connect(suppressEmptyChangeSets: false)
                       .Select(_ => _options.Lookup(id))
                       .DistinctUntilChanged()
                       .ObserveOn(Scheduler.Default);
    }

    public async Task Init()
    {
        _options.AddOrUpdate(await manager.Query(db => db.Options, q => q.Select(ent => ent.FromDatabase())).ConfigureAwait(false));
    }

    public async Task AddOrUpdate<TOption>(string key, TOption value, JsonTypeInfo<TOption> typeInfo)
    {
        OptionEntry entry = OptionEntry.Serialize(key, value, typeInfo);

        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _operations.AddOrUpdate(_options.Lookup, entry).ConfigureAwait(false);
            _options.AddOrUpdate(entry);
        }
        finally
        {
            _mutationGate.Release();
        }
    }
}