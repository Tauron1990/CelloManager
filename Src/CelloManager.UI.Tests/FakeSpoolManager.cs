// ReSharper disable All
using System.Collections.Immutable;
using System.Globalization;
using System.Reactive.Linq;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using DynamicData.Kernel;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the spools in memory and publishes every booking like the server does.</summary>
internal sealed class FakeSpoolManager : ISpoolManager, IDisposable
{
    public SourceCache<SpoolData, EntityId> Spools { get; } = new(spool => spool.Id);

    public Exception? BookingError { get; set; }

    /// <summary>Lets creating, updating and deleting fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>Lets the server refuse creating, updating and deleting without an error.</summary>
    public bool RejectRequests { get; set; }

    public List<SpoolData> Created { get; } = [];

    public List<UpdateSpoolRequest> Updated { get; } = [];

    public List<SpoolData> Deleted { get; } = [];

    public void Dispose() => Spools.Dispose();

    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools => Spools.Connect().Transform(spool => new ReadySpoolModel(spool, this));

    /// <summary>Replaces the count of the spools, for example to delay the first value like the event stream of the client.</summary>
    public IObservable<SpoolAmount>? CountOverride { get; set; }

    public IObservable<SpoolAmount> Count => CountOverride ?? Spools.CountChanged.Select(SpoolAmount.From);

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys => CurrentSpools.Group(model => model.Category).Transform(group => group.Key);

    public Task RunIncrement(SpoolData model) => Book(model, 1);

    public Task RunDecrement(SpoolData model) => Book(model, -1);

    public List<SpoolData> Returned { get; } = [];

    /// <summary>Keeps bookings of the viewer running.</summary>
    public TaskCompletionSource? BookingGate { get; set; }

    public Task RunReturn(SpoolData model)
    {
        Returned.Add(model);
        return Book(model, 1);
    }

    public List<ImmutableList<StockCorrection>> Corrected { get; } = [];

    /// <summary>Keeps the booking of corrections running.</summary>
    public TaskCompletionSource? CorrectionGate { get; set; }

    public async Task<bool> CorrectStock(ImmutableList<StockCorrection> corrections)
    {
        if(CorrectionGate is not null)
        {
            await CorrectionGate.Task;
        }

        return await Run(() =>
                         {
                             Corrected.Add(corrections);
                             foreach (StockCorrection correction in corrections)
                             {
                                 SpoolData current = Spools.Lookup(correction.Id).Value;
                                 Spools.AddOrUpdate(current with { Amount = Math.Clamp(current.Amount.Value + correction.Counted.Value - correction.Shown.Value, 0, 32766) });
                             }

                             return true;
                         });
    }

    public Task<bool> ValidateName(ValidateNameRequest request)
        => Task.FromResult(
            SpoolName.TryParse(request.Name, CultureInfo.InvariantCulture, out SpoolName? name)
         && SpoolCategory.TryParse(request.Category, CultureInfo.InvariantCulture, out SpoolCategory? category)
         && !Contains(name, category));

    public Task<bool> ValidateModifyName(OldValidateNameRequest request)
        => Task.FromResult(
            request is { Name: not null, Category: not null }
         && (SpoolData.CreateId(request.Name, request.Category) == request.Old.Id || !Contains(request.Name, request.Category)));

    public Task<bool> Exist(SpoolName name, SpoolCategory category) => Task.FromResult(Contains(name, category));

    public Task<bool> CanDelete(EntityId spool) => Task.FromResult(Spools.Lookup(spool).HasValue);

    public Task<bool> CreateSpool(SpoolName name, SpoolCategory category, SpoolAmount amount, SpoolAmount needAmount)
        => Run(() =>
               {
                   if(Contains(name, category))
                   {
                       return false;
                   }

                   SpoolData spool = SpoolData.New(name, category, amount, needAmount);
                   Created.Add(spool);
                   Spools.AddOrUpdate(spool);
                   return true;
               });

    public Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
        => Run(() =>
               {
                   // Like the server: only the difference is booked, and a missing spool is created again.
                   Optional<SpoolData> current = Spools.Lookup(old.Id);
                   int newAmount = current.HasValue ? current.Value.Amount.Value + amount.Value - old.Amount.Value : amount.Value;
                   Updated.Add(new UpdateSpoolRequest(old, name, category, amount, needAmount));
                   Spools.Edit(update =>
                               {
                                   update.RemoveKey(old.Id);
                                   update.AddOrUpdate(SpoolData.New(name ?? old.Name, category ?? old.Category, newAmount, needAmount.Value > 0 ? needAmount : SpoolAmount.NotSet));
                               });
                   return true;
               });

    public ExportResult ExportResult { get; set; } = "[]";

    public Task<ExportResult> ExportToJson() => RequestError is not null ? Task.FromException<ExportResult>(RequestError) : Task.FromResult(ExportResult);

    /// <summary>Answers of the imports; an unfinished task keeps the import running.</summary>
    public Task<ErrorMessage?> ImportResult { get; set; } = Task.FromResult<ErrorMessage?>(null);

    public List<string> JsonImports { get; } = [];

    public List<string> LegacyImports { get; } = [];

    public Task<ErrorMessage?> ImportFromJson(string data)
    {
        JsonImports.Add(data);
        return ImportResult;
    }

    public Task<ErrorMessage?> ImportFromLegacy(string data)
    {
        LegacyImports.Add(data);
        return ImportResult;
    }

    public Task<bool> Delete(EntityId spool)
        => Run(() =>
               {
                   Optional<SpoolData> stored = Spools.Lookup(spool);
                   if(!stored.HasValue)
                   {
                       return false;
                   }

                   Deleted.Add(stored.Value);
                   Spools.RemoveKey(spool);
                   return true;
               });

    private async Task Book(SpoolData model, int difference)
    {
        if(BookingError is not null)
        {
            throw BookingError;
        }

        if(BookingGate is not null)
        {
            await BookingGate.Task;
        }

        SpoolData current = Spools.Lookup(model.Id).Value;
        Spools.AddOrUpdate(current with { Amount = current.Amount.Value + difference });
    }

    private bool Contains(SpoolName name, SpoolCategory category) => Spools.Lookup(SpoolData.CreateId(name, category)).HasValue;

    private Task<bool> Run(Func<bool> request)
        => RequestError is not null ? Task.FromException<bool>(RequestError) : Task.FromResult(!RejectRequests && request());
}