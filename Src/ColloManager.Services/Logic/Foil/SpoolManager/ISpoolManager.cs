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
    Task<bool> Delete(SpoolData model);

    Task RunDecrement(SpoolData model);

    Task RunIncrement(SpoolData model);
}