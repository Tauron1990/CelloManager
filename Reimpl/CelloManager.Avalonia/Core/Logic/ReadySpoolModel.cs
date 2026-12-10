using System;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using CelloManager.Core.Data;

namespace CelloManager.Core.Logic;

public sealed class ReadySpoolModel(SpoolData data, SpoolRepository spools)
{
    private readonly object _lock = new();

    public SpoolCategory Category => Data.Category;

    public SpoolName Name => Data.Name;

    public SpoolAmount Amount => Data.Amount;

    public SpoolAmount NeedAmount => Data.NeedAmount;

    public bool NeedAmountSet => Data.NeedAmount > 0;

    public SpoolData Data { get; } = data;

    public static implicit operator SpoolData(ReadySpoolModel model)
        => model.Data;

    public IObservable<Unit> RunDecrement()
        => Observable.Return((Amount, Data, _spools: spools))
                     .ObserveOn(Scheduler.Default)
                     .Synchronize(_lock)
                     .Where(d => d.Amount > 0)
                     .Select(d => d._spools.UpdateSpool(d.Data with { Amount = Data.Amount - 1 }));

    public IObservable<Unit> RunIncrement()
        => Observable.Return((Amount, Data, _spools: spools))
                     .ObserveOn(Scheduler.Default)
                     .Synchronize(_lock)
                     .Where(d => d.Amount != int.MaxValue)
                     .Select(d => d._spools.UpdateSpool(d.Data with { Amount = Data.Amount + 1 }));
}