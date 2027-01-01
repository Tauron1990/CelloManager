using System.Collections.Immutable;
using ColloManager.Services.Data;
using DynamicData;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

public interface ISpoolManager
{
    IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools { get; }
    IObservable<SpoolAmount> Count { get; }
    IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys { get; }
    Task<bool> ValidateName(ValidateNameRequest request);
    Task<bool> ValidateModifyName(OldValidateNameRequest request);
    Task<bool> Exist(SpoolName name, SpoolCategory category);
    Task<bool> CanDelete(EntityId spool);
    Task<bool> CreateSpool(SpoolName name, SpoolCategory category, SpoolAmount amount, SpoolAmount needAmount);
    Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount);
    Task<ExportResult> ExportToJson();
    Task<ErrorMessage?> ImportFromJson(string data);
    Task<ErrorMessage?> ImportFromLegacy(string data);
    Task<bool> Delete(EntityId spool);

    Task RunDecrement(SpoolData model);

    Task RunIncrement(SpoolData model);

    /// <summary>Puts one withdrawn spool back into the stock. Does nothing without a recorded consumption.</summary>
    Task RunReturn(SpoolData model);

    /// <summary>Books all corrections together. Returns false and books nothing if one of the foils no longer exists.</summary>
    Task<bool> CorrectStock(ImmutableList<StockCorrection> corrections);
}