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
                                  .Sort(ReadySpoolSorter.CategoryModelSorter);
                                   #pragma warning restore CS0618 // Type or member is obsolete

        KnowenCategorys = CurrentSpools.Group(m => m.Category).Select(g => g.Key);
    }

    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools { get; }

    public IObservable<SpoolAmount> Count => _repository.SpoolCount;

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys { get; }

    public Task<bool> ValidateName(ValidateNameRequest request)
    {
        if (SpoolName.TryParse(request.Name, CultureInfo.InvariantCulture, out SpoolName? name)
         && SpoolCategory.TryParse(request.Category, CultureInfo.InvariantCulture, out SpoolCategory? category))
        {
            return Task.FromResult(_repository.ValidateName(name, category));
        }

        return Task.FromResult(false);
    }

    public Task<bool> ValidateModifyName(OldValidateNameRequest request)
    {
        EntityId id = SpoolData.CreateId(request.Name ?? string.Empty, request.Category ?? string.Empty);
        return Task.FromResult(id == request.Old.Id || _repository.ValidateName(request.Name, request.Category));
    }

    public Task<bool> Exist(SpoolName name, SpoolCategory category)
        => Task.FromResult(_repository.LookUp(name, category).HasValue);

    public Task<bool> CanDelete(EntityId spool)
        => Task.FromResult(_repository.LookUp(spool).HasValue);


    public Task<bool> CreateSpool(SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if (!_repository.ValidateName(name, category))
        {
            _logger.LogDebug(new EventId(2001, "SpoolCreationRejected"), "Spool creation was ignored because the name was not accepted");
            return Task.FromResult(false);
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
        
        return Task.FromResult(true);
    }

    public Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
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
            return Task.FromResult(true);
        }

        if (_repository.ValidateName(name, category))
        {
            _repository.Edit(u =>
                             {
                                 u.Remove(old);
                                 u.AddOrUpdate(SpoolData.New(name, category, amount) with { NeedAmount = needAmount });
                             });

            _logger.LogInformation(new EventId(2003, "SpoolRenamed"), "Spool renamed in the inventory cache");

            return Task.FromResult(true);
        }

        _logger.LogDebug(new EventId(2004, "SpoolUpdateRejected"), "Spool update was ignored because the new name was not accepted");
            
        return Task.FromResult(false);
    }

    public Task<ExportResult> ExportToJson()
    {
        try
        {
            SpoolData[] array = [.. _repository.SpoolItems];


            string data = JsonSerializer.Serialize(array, SerializerContext.Instance.SpoolDataArray);

            _logger.LogInformation(new EventId(2010, "InventoryExportCompleted"), "Inventory export completed for {SpoolCount} spools", array.Length);
            return Task.FromResult<ExportResult>(data);
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(2011, "InventoryExportFailed"), e, "Inventory export failed");
            return Task.FromResult<ExportResult>(new ErrorMessage(e.GetType().Name, e.Message));
        }
    }

    public async Task<ErrorMessage?> ImportFromJson(string data)
    {
        try
        {
            JsonDocument document;
            
            if (File.Exists(data))
            {
                Stream dataStream = File.OpenRead(data);
                document = await JsonDocument.ParseAsync(dataStream).ConfigureAwait(false);
            }
            else
            {
                document = JsonDocument.Parse(data);
            }
            
            int recordCount = 0;
            ImportResult result = TryImportNewFormat(document);

            switch (result)
            {
                case int records:
                    recordCount = records;
                    break;
                case Exception:
                    recordCount = TryImportOldFormat(document) switch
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
            return new ErrorMessage(e.GetType().Name, e.Message);
        }
    }

    private ImportResult TryImportOldFormat(JsonDocument document)
    {
        int foundRecords = 0;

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

    private ImportResult TryImportNewFormat(JsonDocument document)
    {
        try
        {
            SpoolData[]? array = document.Deserialize<SpoolData[]>(SerializerContext.Instance.SpoolDataArray);

            if (array is null)
            {
                throw new InvalidOperationException("Lesen der Daten Fehlgeschlagen");
            }

            foreach (SpoolData spool in array)
            {
                ImportUpdateData(spool);
            }

            int recordCount = array.Length;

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

    public async Task<ErrorMessage?> ImportFromLegacy(string data)
    {
        try
        {
            if (!File.Exists(data))
            {
                _logger.LogWarning(new EventId(2014, "LegacyImportFileMissing"), "Legacy inventory import skipped because the selected file is missing");
                return null;
            }

            int recordCount = 0;
            CoreDatabase database = new();
            await using (database.ConfigureAwait(false))
            {
                SqliteConnectionStringBuilder builder = new()
                                                        {
                                                            DataSource = data,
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
            return new ErrorMessage(e.GetType().Name, e.Message);
        }
    }

    public Task<bool> Delete(SpoolData model)
    {
        bool result = _repository.Delete(model);
        _logger.LogInformation(new EventId(2005, "SpoolDeleted"), "Spool removed from the inventory cache");

        return Task.FromResult(result);
    }

    public async Task<Unit> RunDecrement(SpoolData model)
        => await (from id in Observable.Return(model.Id)
                                .ObserveOn(Scheduler.Default)
                                .Synchronize(_lock)
           let data = _repository.LookUp(id)
           where data.HasValue && data.Value.Amount > 0
           select _repository.UpdateSpool(data.Value with { Amount = data.Value.Amount - 1 }));

    public async Task<Unit> RunIncrement(SpoolData model)
        => await (from id in Observable.Return(model.Id)
                                .ObserveOn(Scheduler.Default)
                                .Synchronize(_lock)
           let data = _repository.LookUp(id)
           where data.HasValue && data.Value.Amount > 0
           select _repository.UpdateSpool(data.Value with { Amount = data.Value.Amount + 1 }));
}