using System.Reactive;
using System.Reactive.Threading.Tasks;
using ColloManager.Services.Data;
using SpoolAmount = ColloManager.Services.Data.SpoolAmount;
using SpoolCategory = ColloManager.Services.Data.SpoolCategory;
using SpoolName = ColloManager.Services.Data.SpoolName;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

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
        => spools.RunDecrement(Data).ToObservable();

    public IObservable<Unit> RunIncrement()
        => spools.RunIncrement(Data).ToObservable();

    public IObservable<Unit> RunReturn()
        => spools.RunReturn(Data).ToObservable();
}