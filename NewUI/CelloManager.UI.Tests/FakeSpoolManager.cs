using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the spools in memory and publishes every booking like the server does.</summary>
internal sealed class FakeSpoolManager : ISpoolManager, IDisposable
{
    public SourceCache<SpoolData, EntityId> Spools { get; } = new(spool => spool.Id);

    public Exception? BookingError { get; set; }

    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools => Spools.Connect().Transform(spool => new ReadySpoolModel(spool, this));

    public IObservable<SpoolAmount> Count => throw new NotSupportedException();

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys => throw new NotSupportedException();

    public Task RunIncrement(SpoolData model) => Book(model, 1);

    public Task RunDecrement(SpoolData model) => Book(model, -1);

    private Task Book(SpoolData model, int difference)
    {
        if (BookingError is not null)
        {
            return Task.FromException(BookingError);
        }

        SpoolData current = Spools.Lookup(model.Id).Value;
        Spools.AddOrUpdate(current with { Amount = current.Amount.Value + difference });
        return Task.CompletedTask;
    }

    public Task<bool> ValidateName(ValidateNameRequest request) => throw new NotSupportedException();

    public Task<bool> ValidateModifyName(OldValidateNameRequest request) => throw new NotSupportedException();

    public Task<bool> Exist(SpoolName name, SpoolCategory category) => throw new NotSupportedException();

    public Task<bool> CanDelete(EntityId spool) => throw new NotSupportedException();

    public Task<bool> CreateSpool(SpoolName name, SpoolCategory category, SpoolAmount amount, SpoolAmount needAmount) => throw new NotSupportedException();

    public Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount) => throw new NotSupportedException();

    public Task<ExportResult> ExportToJson() => throw new NotSupportedException();

    public Task<ErrorMessage?> ImportFromJson(string data) => throw new NotSupportedException();

    public Task<ErrorMessage?> ImportFromLegacy(string data) => throw new NotSupportedException();

    public Task<bool> Delete(SpoolData model) => throw new NotSupportedException();

    public void Dispose() => Spools.Dispose();
}
