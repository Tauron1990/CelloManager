using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using DynamicData;

namespace CelloManager.Core.Data;

public sealed class OptionsRepository(ErrorDispatcher errorDispatcher, DataOperationManager manager)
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

    private readonly SourceCache<OptionEntry, EntityId> _options = new(ent => ent.Id);

    public IObservable<IChangeSet<OptionEntry, EntityId>> OptionChanges => _options.Connect();

    public async Task Init()
    {
        _options.AddOrUpdate(await manager.Query(db => db.Options, q => q.Select(ent => ent.FromDatabase())).ConfigureAwait(false));
    }

    public async Task AddOrUpdate<TOption>(string key, TOption value, JsonTypeInfo<TOption> typeInfo)
    {
        OptionEntry entry = OptionEntry.Serialize(key, value, typeInfo);

        await _operations.AddOrUpdate(_options.Lookup, entry).ConfigureAwait(false);
        _options.AddOrUpdate(entry);
    }
}