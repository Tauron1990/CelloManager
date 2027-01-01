using System.Collections.Immutable;
using System.Globalization;
using System.Reactive.Linq;
using System.Text.Json;
using CelloManager.Core.Comp;
using CelloManager.Core.Comp.OldData;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using DynamicData.Alias;
using DynamicData.Kernel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

public sealed class SpoolManager : ISpoolManager
{
    private readonly ImportFileResolver _importFiles;
    private readonly ILogger<SpoolManager> _logger;
    private readonly SpoolRepository _repository;
    private readonly IStockHistoryManager _stockHistory;

    public SpoolManager(SpoolRepository repository, IStockHistoryManager stockHistory, ImportFileResolver importFiles, ILogger<SpoolManager> logger)
    {
        _repository = repository;
        _stockHistory = stockHistory;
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
        if(SpoolName.TryParse(request.Name, CultureInfo.InvariantCulture, out SpoolName? name)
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
        => CreateSpool(StockMovementKind.InitialStock, name, category, amount, needAmount);

    private async Task<bool> CreateSpool(StockMovementKind kind, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if(amount < 0)
        {
            amount = 0;
        }

        if(!_repository.ValidateName(name, category))
        {
            _logger.LogDebug(new EventId(2001, "SpoolCreationRejected"), "Spool creation was ignored because the name was not accepted");
            return false;
        }

        SpoolData data = SpoolData.New(name, category, amount, needAmount);

        bool created = await _repository.ChangeSpool(data.Id, kind, current => current.HasValue ? null : data).ConfigureAwait(false);

        if(created)
        {
            _logger.LogInformation(new EventId(2000, "SpoolCreated"), "Spool added to the inventory cache");
            return true;
        }

        _logger.LogDebug(new EventId(2001, "SpoolCreationRejected"), "Spool creation was ignored because the name was not accepted");
        return false;
    }

    public Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
        => UpdateSpool(StockMovementKind.Correction, old, name, category, amount, needAmount);

    private async Task<bool> UpdateSpool(StockMovementKind kind, SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
    {
        if(needAmount <= 0)
        {
            needAmount = -1;
        }

        bool isRename = SpoolData.CreateId(name ?? old.Name, category ?? old.Category) != old.Id;

        // An update is a delivery to the warehouse: a spool that no longer exists is created again on purpose.
        bool updated = await _repository.ChangeSpool(old.Id, kind, current =>
                                                             {
                                                                 SpoolAmount newAmount = current.HasValue ? ApplyDifference(current.Value.Amount, old.Amount, amount) : Math.Max(0, amount.Value);
                                                                 if(!isRename)
                                                                 {
                                                                     return old with { Amount = newAmount, NeedAmount = needAmount };
                                                                 }

                                                                 return _repository.ValidateName(name, category) ? SpoolData.New(name, category, newAmount, needAmount) : null;
                                                             }).ConfigureAwait(false);

        LogUpdate(updated, isRename);
        return updated;
    }

    public Task<ExportResult> ExportToJson()
    {
        try
        {
            InventoryData data = new([.. _repository.SpoolItems], [.. _repository.PriceItems]);
            string json = JsonSerializer.Serialize(data, SerializerContext.Instance.InventoryData);

            _logger.LogInformation(new EventId(2010, "InventoryExportCompleted"), "Inventory export completed for {SpoolCount} spools and {PriceCount} prices", data.Spools.Length, data.Prices.Length);
            return Task.FromResult<ExportResult>(json);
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
            if(document is null)
            {
                return ImportFileUnavailable();
            }

            if(!JsonImportReader.TryRead(document.RootElement, out InventoryData? inventory, out ErrorMessage? error))
            {
                _logger.LogWarning(new EventId(2017, "JsonImportRejected"), "JSON inventory import rejected because the content is invalid");
                return error;
            }

            return await ImportInventory(inventory).ConfigureAwait(false);
        }
        catch (JsonException e)
        {
            _logger.LogWarning(new EventId(2017, "JsonImportRejected"), e, "JSON inventory import rejected because the content is not valid JSON");
            return JsonImportReader.CreateError("Die Daten sind kein gültiges JSON");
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

    public async Task<ErrorMessage?> ImportFromLegacy(string data)
    {
        try
        {
            if(ResolveImportFile(data, ".db") is not { } path)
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

    public async Task<bool> Delete(EntityId spool)
    {
        bool result = await _repository.Delete(spool).ConfigureAwait(false);

        if(result)
        {
            _logger.LogInformation(new EventId(2005, "SpoolDeleted"), "Spool removed from the inventory cache");
        }

        return result;
    }

    public Task RunDecrement(SpoolData model) => BookSingle(model, StockMovementKind.Withdrawal);

    public Task RunIncrement(SpoolData model) => BookSingle(model, StockMovementKind.Receipt);

    public Task RunReturn(SpoolData model) => BookSingle(model, StockMovementKind.Return);

    public async Task<bool> CorrectStock(ImmutableList<StockCorrection> corrections)
    {
        // On the first visit the user interface calls the manager without the endpoint, which also checks the input.
        if(!StockCorrection.AreValid(corrections))
        {
            throw new ArgumentException("The corrections are invalid.", nameof(corrections));
        }

        bool booked = await _repository.CorrectStock(corrections).ConfigureAwait(false);
        if(booked)
        {
            _logger.LogInformation(new EventId(2018, "StockCorrected"), "{CorrectionCount} stock corrections were booked", corrections.Count);
        }
        else
        {
            _logger.LogDebug(new EventId(2019, "StockCorrectionRejected"), "The stock corrections were rejected because a spool no longer exists");
        }

        return booked;
    }

    // Reads the setting before the repository is locked. The stream starts with the current value.
    private async Task BookSingle(SpoolData model, StockMovementKind kind)
    {
        UndoSettings settings = await _stockHistory.Settings.FirstAsync();
        await _repository.BookSingle(model.Id, kind, TimeSpan.FromMinutes(settings.Minutes)).ConfigureAwait(false);
    }

    // The client may have edited an outdated amount. Booking only its difference keeps the changes made in the meantime.
    private static SpoolAmount ApplyDifference(SpoolAmount current, SpoolAmount old, SpoolAmount requested)
        => Math.Clamp(current.Value + requested.Value - old.Value, 0, short.MaxValue - 1);

    private void LogUpdate(bool updated, bool isRename)
    {
        if(!updated)
        {
            _logger.LogDebug(new EventId(2004, "SpoolUpdateRejected"), "Spool update was ignored because the new name was not accepted");
            return;
        }

        if(isRename)
        {
            _logger.LogInformation(new EventId(2003, "SpoolRenamed"), "Spool renamed in the inventory cache");
            return;
        }

        _logger.LogInformation(new EventId(2002, "SpoolUpdated"), "Spool updated in the inventory cache");
    }

    private async Task<JsonDocument?> OpenJsonDocument(string data)
    {
        // Imports are JSON arrays; everything else that is not a JSON object either is treated as a path.
        if(data.AsSpan().TrimStart() is ['[' or '{', ..])
        {
            return JsonDocument.Parse(data);
        }

        if(ResolveImportFile(data, ".json") is not { } path)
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
        if(file.FullPath is null)
        {
            _logger.LogWarning(new EventId(2014, "ImportFileRejected"), "Inventory import skipped because the file was rejected: {Reason}", file.RejectionReason);
        }

        return file.FullPath;
    }

    // Deliberately identical for missing and forbidden files, so that clients cannot probe the file system.
    private static ErrorMessage ImportFileUnavailable() => new("Datei", "Die Datei existiert nicht oder ist nicht für den Import freigegeben");

    private async Task<ErrorMessage?> ImportInventory(InventoryData data)
    {
        var imported = 0;
        foreach (PriceDefinition price in data.Prices)
        {
            await _repository.UpdatePrice(price).ConfigureAwait(false);
            imported++;
        }

        foreach (SpoolData spool in data.Spools)
        {
            if(await ImportUpdateData(spool).ConfigureAwait(false))
            {
                imported++;
            }
        }

        int total = data.Spools.Length + data.Prices.Length;
        _logger.LogInformation(new EventId(2012, "JsonImportCompleted"), "JSON inventory import stored {ImportedCount} of {RecordCount} records", imported, total);
        return imported == total
            ? null
            : new ErrorMessage("Import", $"Nur {imported} von {total} Datensätzen wurden importiert");
    }

    private Task<bool> ImportUpdateData(SpoolData spool)
    {
        Optional<SpoolData> old = _repository.LookUp(spool.Name, spool.Category);

        return old.HasValue
            ? UpdateSpool(StockMovementKind.Import, old.Value, spool.Name, spool.Category, spool.Amount, spool.NeedAmount)
            : CreateSpool(StockMovementKind.Import, spool.Name, spool.Category, spool.Amount, spool.NeedAmount);
    }

    private async Task<int> ImportLegacyDatabase(string path)
    {
        var recordCount = 0;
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

                if(old.HasValue)
                {
                    await UpdateSpool(StockMovementKind.Import, old.Value, spool.Name, spool.Type, spool.Amount, spool.Neededamount).ConfigureAwait(false);
                }
                else
                {
                    await CreateSpool(StockMovementKind.Import, spool.Name, spool.Type, spool.Amount, spool.Neededamount).ConfigureAwait(false);
                }
            }
        }

        return recordCount;
    }
}