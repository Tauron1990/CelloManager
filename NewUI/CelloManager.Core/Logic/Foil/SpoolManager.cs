using System.Globalization;
using System.Text.Json;
using CelloManager.Core.Comp;
using CelloManager.Core.Comp.OldData;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using DynamicData.Alias;
using DynamicData.Kernel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

public sealed class SpoolManager : ISpoolManager
{
    private readonly ILogger<SpoolManager> _logger;
    private readonly SpoolRepository _repository;
    private readonly ImportFileResolver _importFiles;

    public SpoolManager(SpoolRepository repository, ImportFileResolver importFiles, ILogger<SpoolManager> logger)
    {
        _repository = repository;
        _importFiles = importFiles;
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


    public async Task<bool> CreateSpool(SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if (amount < 0)
        {
            amount = 0;
        }

        if (!_repository.ValidateName(name, category))
        {
            _logger.LogDebug(new EventId(2001, "SpoolCreationRejected"), "Spool creation was ignored because the name was not accepted");
            return false;
        }

        SpoolData data = SpoolData.New(name, category, amount, needAmount);

        bool created = await TryAdd(data).ConfigureAwait(false);

        if (created)
        {
            _logger.LogInformation(new EventId(2000, "SpoolCreated"), "Spool added to the inventory cache");
            return true;
        }

        _logger.LogDebug(new EventId(2001, "SpoolCreationRejected"), "Spool creation was ignored because the name was not accepted");
        return false;
    }

    public async Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if (needAmount <= 0)
        {
            needAmount = -1;
        }

        bool isRename = SpoolData.CreateId(name ?? old.Name, category ?? old.Category) != old.Id;

        // An update is a delivery to the warehouse: a spool that no longer exists is created again on purpose.
        bool updated = await _repository.ChangeSpool(old.Id, current =>
        {
            SpoolAmount newAmount = current.HasValue ? ApplyDifference(current.Value.Amount, old.Amount, amount) : amount;
            if (!isRename)
            {
                return old with { Amount = newAmount, NeedAmount = needAmount };
            }

            return _repository.ValidateName(name, category) ? SpoolData.New(name, category, newAmount, needAmount) : null;
        }).ConfigureAwait(false);

        LogUpdate(updated, isRename);
        return updated;
    }

    // The client may have edited an outdated amount. Booking only its difference keeps the changes made in the meantime.
    private static SpoolAmount ApplyDifference(SpoolAmount current, SpoolAmount old, SpoolAmount requested)
        => Math.Clamp(current.Value + requested.Value - old.Value, 0, short.MaxValue - 1);

    private void LogUpdate(bool updated, bool isRename)
    {
        if (!updated)
        {
            _logger.LogDebug(new EventId(2004, "SpoolUpdateRejected"), "Spool update was ignored because the new name was not accepted");
            return;
        }

        if (isRename)
        {
            _logger.LogInformation(new EventId(2003, "SpoolRenamed"), "Spool renamed in the inventory cache");
            return;
        }

        _logger.LogInformation(new EventId(2002, "SpoolUpdated"), "Spool updated in the inventory cache");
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
        JsonDocument? document = null;
        try
        {
            document = await OpenJsonDocument(data).ConfigureAwait(false);
            if (document is null)
            {
                return ImportFileUnavailable();
            }

            int recordCount = 0;
            ImportResult result = await TryImportNewFormat(document).ConfigureAwait(false);

            recordCount = result switch
            {
                int records => records,
                Exception => await TryImportOldFormat(document).ConfigureAwait(false) switch
                {
                    int records => records,
                    Exception e => throw e,
                },
                _ => recordCount,
            };

            _logger.LogInformation(new EventId(2012, "JsonImportCompleted"), "JSON inventory import processed {SpoolCount} records", recordCount);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(2013, "JsonImportFailed"), e, "JSON inventory import failed");
            return new ErrorMessage(e.GetType().Name, e.Message);
        }
        finally
        {
            document?.Dispose();
        }
    }

    private async Task<JsonDocument?> OpenJsonDocument(string data)
    {
        // Imports are JSON arrays; everything else that is not a JSON object either is treated as a path.
        if (data.AsSpan().TrimStart() is ['[' or '{', ..])
        {
            return JsonDocument.Parse(data);
        }

        if (ResolveImportFile(data, ".json") is not { } path)
        {
            return null;
        }

        FileStream dataStream = File.OpenRead(path);
        await using (dataStream.ConfigureAwait(false))
        {
            return await JsonDocument.ParseAsync(dataStream).ConfigureAwait(false);
        }
    }

    private string? ResolveImportFile(string data, string extension)
    {
        ImportFileResult file = _importFiles.Resolve(data, extension);
        if (file.FullPath is null)
        {
            _logger.LogWarning(new EventId(2014, "ImportFileRejected"), "Inventory import skipped because the file was rejected: {Reason}", file.RejectionReason);
        }

        return file.FullPath;
    }

    // Deliberately identical for missing and forbidden files, so that clients cannot probe the file system.
    private static ErrorMessage ImportFileUnavailable() => new("Datei", "Die Datei existiert nicht oder ist nicht für den Import freigegeben");

    private async Task<ImportResult> TryImportOldFormat(JsonDocument document)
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

            SpoolData data = SpoolData.New(name, category, amount, needAmount);
            
            await ImportUpdateData(data).ConfigureAwait(false);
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

    private async Task<ImportResult> TryImportNewFormat(JsonDocument document)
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
                await ImportUpdateData(spool).ConfigureAwait(false);
            }

            int recordCount = array.Length;

            return recordCount;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            return e;
        }
    }

    private async Task ImportUpdateData(SpoolData spool)
    {
        Optional<SpoolData> old = _repository.LookUp(spool.Name, spool.Category);

        if (old.HasValue)
        {
            await UpdateSpool(old.Value, spool.Name, spool.Category, spool.Amount, spool.NeedAmount).ConfigureAwait(false);
        }
        else
        {
            await CreateSpool(spool.Name, spool.Category, spool.Amount, spool.NeedAmount).ConfigureAwait(false);
        }
    }

    public async Task<ErrorMessage?> ImportFromLegacy(string data)
    {
        try
        {
            if (ResolveImportFile(data, ".db") is not { } path)
            {
                return ImportFileUnavailable();
            }

            int recordCount = await ImportLegacyDatabase(path).ConfigureAwait(false);

            _logger.LogInformation(new EventId(2015, "LegacyImportCompleted"), "Legacy inventory import processed {SpoolCount} records", recordCount);
            return null;
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(2016, "LegacyImportFailed"), e, "Legacy inventory import failed");
            return new ErrorMessage(e.GetType().Name, e.Message);
        }
    }

    private async Task<int> ImportLegacyDatabase(string path)
    {
        int recordCount = 0;
        CoreDatabase database = new();
        await using (database.ConfigureAwait(false))
        {
            // A pooled connection would keep the file locked after the import.
            SqliteConnectionStringBuilder builder = new()
                                                    {
                                                        DataSource = path,
                                                        Mode = SqliteOpenMode.ReadOnly,
                                                        Pooling = false,
                                                    };

            database.Database.SetConnectionString(builder.ConnectionString);

            await foreach (CelloSpoolEntity spool in database.CelloSpools)
            {
                recordCount++;
                Optional<SpoolData> old = _repository.LookUp(spool.Name, spool.Type);

                if (old.HasValue)
                {
                    await UpdateSpool(old.Value, spool.Name, spool.Type, spool.Amount, spool.Neededamount).ConfigureAwait(false);
                }
                else
                {
                    await CreateSpool(spool.Name, spool.Type, spool.Amount, spool.Neededamount).ConfigureAwait(false);
                }
            }
        }

        return recordCount;
    }

    public async Task<bool> Delete(SpoolData model)
    {
        bool result = await _repository.Delete(model).ConfigureAwait(false);
        _logger.LogInformation(new EventId(2005, "SpoolDeleted"), "Spool removed from the inventory cache");

        return result;
    }

    public Task RunDecrement(SpoolData model)
        => _repository.ChangeSpool(
            model.Id,
            current => current.HasValue && current.Value.Amount > 0 ? current.Value with { Amount = current.Value.Amount - 1 } : null);

    public Task RunIncrement(SpoolData model)
        => _repository.ChangeSpool(
            model.Id,
            current => current.HasValue && current.Value.Amount >= 0 ? current.Value with { Amount = current.Value.Amount + 1 } : null);

    private Task<bool> TryAdd(SpoolData data)
        => _repository.ChangeSpool(data.Id, current => current.HasValue ? null : data);
}