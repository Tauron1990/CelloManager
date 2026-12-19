using System.Globalization;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Text.Json;
using CelloManager.Core.Comp;
using CelloManager.Core.Comp.OldData;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic;
using DynamicData;
using DynamicData.Alias;
using DynamicData.Kernel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Zio;
using EntityId = ColloManager.Services.Data.EntityId;
using SpoolAmount = ColloManager.Services.Data.SpoolAmount;
using SpoolCategory = ColloManager.Services.Data.SpoolCategory;
using SpoolName = ColloManager.Services.Data.SpoolName;

namespace CelloManager.Core.Logic;

public sealed class SpoolManager : ISpoolManager
{
    private readonly ILogger<SpoolManager> _logger;
    private readonly SpoolRepository _repository;
    private readonly Lock _lock = new();

    public SpoolManager(SpoolRepository repository, ILogger<SpoolManager> logger)
    {
        _repository = repository;
        _logger = logger;
        #pragma warning disable CS0618 // Type or member is obsolete
        CurrentSpools = repository.Spools
                                  .Select(set => new ReadySpoolModel(set, this))
                                  .Sort(ReadySpoolSorter.CategoryModelSorter)
                                   #pragma warning restore CS0618 // Type or member is obsolete
                                  .Group(m => m.Category);

        KnowenCategorys = CurrentSpools.Select(g => g.Key);
    }

    public IObservable<IGroupChangeSet<ReadySpoolModel, EntityId, SpoolCategory>> CurrentSpools { get; }

    public IObservable<SpoolAmount> Count => _repository.SpoolCount;

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys { get; }

    public IObservable<bool> ValidateName(IObservable<ValidateNameRequest> requests)
    {
        return requests
              .CombineLatest(
                   _repository.Spools
                              .QueryWhenChanged()
                              .Select(_ => Unit.Default)
                              .StartWith(Unit.Default),
                   (r, _) => r)
              .Select(Validator);

        bool Validator(ValidateNameRequest r)
        {
            if (SpoolName.TryParse(r.Name, CultureInfo.InvariantCulture, out SpoolName? name)
             && SpoolCategory.TryParse(r.Category, CultureInfo.InvariantCulture, out SpoolCategory? category))
            {
                return _repository.ValidateName(name, category);
            }

            return false;
        }
    }

    public IObservable<bool> ValidateModifyName(IObservable<OldValidateNameRequest> requests) =>
        requests
           .CombineLatest(
                _repository.Spools
                           .QueryWhenChanged()
                           .Select(_ => Unit.Default)
                           .StartWith(Unit.Default),
                (r, _) => r)
           .Select(r =>
                   {
                       EntityId id = SpoolData.CreateId(r.Name ?? string.Empty, r.Category ?? string.Empty);
                       return id == r.Old.Data.Id || _repository.ValidateName(r.Name, r.Category);
                   });

    public bool Exist(SpoolName name, SpoolCategory category)
        => _repository.LookUp(name, category).HasValue;

    public IObservable<bool> CanDelete(ReadySpoolModel model)
        => _repository.Spools.QueryWhenChanged().Select(l => l.Keys.Contains(model.Data.Id));


    public void CreateSpool(SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if (!_repository.ValidateName(name, category))
        {
            _logger.LogDebug(new EventId(2001, "SpoolCreationRejected"), "Spool creation was ignored because the name was not accepted");
            return;
        }

        if (amount < 0)
        {
            amount = 0;
        }

        SpoolData data = SpoolData.New(name, category, amount);
        if (needAmount > 0)
        {
            data = data with { NeedAmount = needAmount };
        }

        _repository.UpdateSpool(data);

        _logger.LogInformation(new EventId(2000, "SpoolCreated"), "Spool added to the inventory cache");
    }

    public void UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if (needAmount <= 0)
        {
            needAmount = -1;
        }

        EntityId id = SpoolData.CreateId(name ?? old.Name, category ?? old.Category);

        if (id == old.Id)
        {
            _repository.UpdateSpool(old with { Amount = amount, NeedAmount = needAmount });

            _logger.LogInformation(new EventId(2002, "SpoolUpdated"), "Spool updated in the inventory cache");
        }
        else if (_repository.ValidateName(name, category))
        {
            _repository.Edit(u =>
                             {
                                 u.Remove(old);
                                 u.AddOrUpdate(SpoolData.New(name, category, amount) with { NeedAmount = needAmount });
                             });

            _logger.LogInformation(new EventId(2003, "SpoolRenamed"), "Spool renamed in the inventory cache");
        }
        else
        {
            _logger.LogDebug(new EventId(2004, "SpoolUpdateRejected"), "Spool update was ignored because the new name was not accepted");
        }
    }

    public async Task<Exception?> ExportToJson(FileEntryAsync path)
    {
        try
        {
            SpoolData[] array = [.. _repository.SpoolItems];

            Stream stream = await path.OpenAsync(FileMode.Create, FileAccess.Write).ConfigureAwait(false);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, array, SerializerContext.Instance.SpoolDataArray).ConfigureAwait(false);
            }

            _logger.LogInformation(new EventId(2010, "InventoryExportCompleted"), "Inventory export completed for {SpoolCount} spools", array.Length);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(2011, "InventoryExportFailed"), e, "Inventory export failed");
            return e;
        }
    }

    public async Task<Exception?> ImportFromJson(FileEntryAsync path)
    {
        try
        {
            int recordCount = 0;
            ImportResult result = await TryImportNewFormat(path).ConfigureAwait(false);

            switch (result)
            {
                case int records:
                    recordCount = records;
                    break;
                case Exception:
                    recordCount = await TryImportOldFormat(path).ConfigureAwait(false) switch
                    {
                        int records => records,
                        Exception e => throw e,
                    };
                    break;
            }

            _logger.LogInformation(new EventId(2012, "JsonImportCompleted"), "JSON inventory import processed {SpoolCount} records", recordCount);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(2013, "JsonImportFailed"), e, "JSON inventory import failed");
            return e;
        }
    }

    private async Task<ImportResult> TryImportOldFormat(FileEntryAsync path)
    {
        int foundRecords = 0;

        Stream reader = await path.OpenAsync(FileMode.Open, FileAccess.Read).ConfigureAwait(false);
        await using (reader.ConfigureAwait(false))
        {
            using JsonDocument document = await JsonDocument.ParseAsync(reader).ConfigureAwait(false);

            foreach (JsonElement spoolEntry in document.RootElement.EnumerateArray())
            {
                var name = string.Empty;
                var category = string.Empty;
                var needAmount = 0;
                var amount = 0;

                name = ReadJsonProperty(spoolEntry, name, ref category, ref needAmount, ref amount);

                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
                {
                    continue;
                }

                SpoolData data = SpoolData.New(name, category, amount);
                if (needAmount != -1)
                {
                    data = data with { NeedAmount = needAmount };
                }

                ImportUpdateData(data);
                foundRecords++;
            }
        }

        return foundRecords;
    }

    private static string ReadJsonProperty(JsonElement spoolEntry, string name, ref string category, ref int needAmount, ref int amount)
    {
        foreach (JsonProperty spoolDataValue in spoolEntry.EnumerateObject())
        {
            switch (spoolDataValue.Name)
            {
                case "Name":
                    name = spoolDataValue.Value.GetString() ?? string.Empty;
                    break;
                case "Category":
                    category = spoolDataValue.Value.GetString() ?? string.Empty;
                    break;
                case "NeedAmount":
                    needAmount = spoolDataValue.Value.GetInt32();
                    break;
                case "Amount":
                    amount = spoolDataValue.Value.GetInt32();
                    break;
            }
        }

        return name;
    }

    private async Task<ImportResult> TryImportNewFormat(FileEntryAsync path)
    {
        try
        {
            int recordCount;
            Stream stream = await path.OpenAsync(FileMode.Open, FileAccess.Read).ConfigureAwait(false);
            await using (stream.ConfigureAwait(false))
            {
                SpoolData[]? array = await JsonSerializer.DeserializeAsync<SpoolData[]>(stream, SerializerContext.Instance.SpoolDataArray).ConfigureAwait(false);

                if (array is null)
                {
                    throw new InvalidOperationException("Lesen der Daten Fehlgeschlagen");
                }

                foreach (SpoolData spool in array)
                {
                    ImportUpdateData(spool);
                }

                recordCount = array.Length;
            }

            return recordCount;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            return e;
        }
    }

    private void ImportUpdateData(SpoolData spool)
    {
        Optional<SpoolData> old = _repository.LookUp(spool.Name, spool.Category);

        if (old.HasValue)
        {
            UpdateSpool(old.Value, spool.Name, spool.Category, spool.Amount, spool.NeedAmount);
        }
        else
        {
            CreateSpool(spool.Name, spool.Category, spool.Amount, spool.NeedAmount);
        }
    }

    public async Task<Exception?> ImportFromLegacy(FileEntryAsync path)
    {
        try
        {
            if (!await path.ExistsAsync().ConfigureAwait(false))
            {
                _logger.LogWarning(new EventId(2014, "LegacyImportFileMissing"), "Legacy inventory import skipped because the selected file is missing");
                return null;
            }

            string pathString = await path.FileSystem.ConvertPathToInternalAsync(path.Path).ConfigureAwait(false);
            
            int recordCount = 0;
            CoreDatabase database = new();
            await using (database.ConfigureAwait(false))
            {
                SqliteConnectionStringBuilder builder = new()
                                                        {
                                                            DataSource = pathString,
                                                        };

                database.Database.SetConnectionString(builder.ConnectionString);

                await foreach (CelloSpoolEntity spool in database.CelloSpools)
                {
                    recordCount++;
                    Optional<SpoolData> old = _repository.LookUp(spool.Name, spool.Type);

                    if (old.HasValue)
                    {
                        UpdateSpool(old.Value, spool.Name, spool.Type, spool.Amount, spool.Neededamount);
                    }
                    else
                    {
                        CreateSpool(spool.Name, spool.Type, spool.Amount, spool.Neededamount);
                    }
                }
            }

            _logger.LogInformation(new EventId(2015, "LegacyImportCompleted"), "Legacy inventory import processed {SpoolCount} records", recordCount);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(2016, "LegacyImportFailed"), e, "Legacy inventory import failed");
            return e;
        }
    }

    public void Delete(ReadySpoolModel model)
    {
        _repository.Delete(model.Data);
        _logger.LogInformation(new EventId(2005, "SpoolDeleted"), "Spool removed from the inventory cache");
    }

    public IObservable<Unit> RunDecrement(ReadySpoolModel model)
        => from id in Observable.Return(model.Data.Id)
                                .ObserveOn(Scheduler.Default)
                                .Synchronize(_lock)
           let data = _repository.LookUp(id)
           where data.HasValue && data.Value.Amount > 0
           select _repository.UpdateSpool(data.Value with { Amount = data.Value.Amount - 1 });

    public IObservable<Unit> RunIncrement(ReadySpoolModel model)
        => from id in Observable.Return(model.Data.Id)
                                .ObserveOn(Scheduler.Default)
                                .Synchronize(_lock)
           let data = _repository.LookUp(id)
           where data.HasValue && data.Value.Amount > 0
           select _repository.UpdateSpool(data.Value with { Amount = data.Value.Amount + 1 });
}