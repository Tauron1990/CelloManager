using System.Reactive;
using ColloManager.Services.Data;
using DynamicData;
using Zio;

namespace ColloManager.Services.Logic;

public interface ISpoolManager
{
    IObservable<IGroupChangeSet<ReadySpoolModel, EntityId, SpoolCategory>> CurrentSpools { get; }
    IObservable<SpoolAmount> Count { get; }
    IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys { get; }
    IObservable<bool> ValidateName(IObservable<ValidateNameRequest> requests);
    IObservable<bool> ValidateModifyName(IObservable<OldValidateNameRequest> requests);
    bool Exist(SpoolName name, SpoolCategory category);
    IObservable<bool> CanDelete(ReadySpoolModel model);
    void CreateSpool(SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount);
    void UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount);
    Task<Exception?> ExportToJson(FileEntryAsync path);
    Task<Exception?> ImportFromJson(FileEntryAsync path);
    Task<Exception?> ImportFromLegacy(FileEntryAsync path);
    void Delete(ReadySpoolModel model);

    public IObservable<Unit> RunDecrement(ReadySpoolModel model);

    public IObservable<Unit> RunIncrement(ReadySpoolModel model);
}