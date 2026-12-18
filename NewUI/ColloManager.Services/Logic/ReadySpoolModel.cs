using System.Reactive;
using ColloManager.Services.Data;
using SpoolAmount = ColloManager.Services.Data.SpoolAmount;
using SpoolCategory = ColloManager.Services.Data.SpoolCategory;
using SpoolName = ColloManager.Services.Data.SpoolName;

namespace ColloManager.Services.Logic;

public sealed class ReadySpoolModel(SpoolData data, ISpoolManager spools)
{
    public SpoolCategory Category => Data.Category;

    public SpoolName Name => Data.Name;

    public SpoolAmount Amount => Data.Amount;

    public SpoolAmount NeedAmount => Data.NeedAmount;

    public bool NeedAmountSet => Data.NeedAmount > 0;

    public SpoolData Data { get; } = data;

    public static implicit operator SpoolData(ReadySpoolModel model)
        => model.Data;

    public IObservable<Unit> RunDecrement()
        => spools.RunDecrement(this);

    public IObservable<Unit> RunIncrement()
        => spools.RunIncrement(this);
}