// ReSharper disable All

using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;

namespace CelloManager.UI.Tests;

/// <summary>Keeps movements in memory and answers queries like the server does.</summary>
internal sealed class FakeStockHistoryManager : IStockHistoryManager, IDisposable
{
    private readonly List<StockMovement> _movements = [];

    public FakeStockHistoryManager() => Current.OnNext(new UndoSettings(5));

    public SourceCache<StockHistoryFoil, EntityId> History { get; } = new(foil => foil.Id);

    public ReplaySubject<UndoSettings> Current { get; } = new(1);

    /// <summary>False until the server has answered; must be set before the page is opened.</summary>
    public bool IsConnected { get; set; } = true;

    /// <summary>The rejection of the server when the time is saved.</summary>
    public ErrorMessage? Rejection { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>Delays the answers; the content is the one at the time of the request.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public List<UndoSettings> Saved { get; } = [];

    public List<StockMovementQuery> Queries { get; } = [];

    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => History.Connect();

    public IObservable<UndoSettings> Settings => IsConnected ? Current : Observable.Never<UndoSettings>();

    public void Dispose()
    {
        History.Dispose();
        Current.Dispose();
    }

    public void SetConsumption(SpoolData foil, int consumption)
        => History.AddOrUpdate(new StockHistoryFoil(foil.Id, foil.Name, foil.Category, false, consumption, _movements.Count));

    public void Record(SpoolData foil, StockMovementKind kind, int amount, DateTimeOffset? time = null)
    {
        _movements.Add(new StockMovement(_movements.Count + 1, time ?? DateTimeOffset.UnixEpoch, foil.Id, foil.Name, foil.Category, kind, amount, foil.Amount.Value));
        History.AddOrUpdate(new StockHistoryFoil(foil.Id, foil.Name, foil.Category, kind == StockMovementKind.Deletion, 0, _movements.Count));
    }

    public void Rename(SpoolData old, SpoolData renamed)
    {
        for (var index = 0; index < _movements.Count; index++)
        {
            if(_movements[index].SpoolId == old.Id)
            {
                _movements[index] = _movements[index] with { SpoolId = renamed.Id, Name = renamed.Name, Category = renamed.Category };
            }
        }

        History.Edit(update =>
                     {
                         update.RemoveKey(old.Id);
                         update.AddOrUpdate(new StockHistoryFoil(renamed.Id, renamed.Name, renamed.Category, false, 0, _movements.Count));
                     });
    }

    public async Task<StockMovementPage> GetMovements(StockMovementQuery query)
    {
        Queries.Add(query);
        if(RequestError is not null)
        {
            throw RequestError;
        }

        StockMovement[] found =
        [
            .. _movements.Where(movement => query.Foil is null || movement.SpoolId == query.Foil)
                         .Where(movement => query.Group is null || movement.Kind.GetGroup() == query.Group)
                         .Where(movement => query.Before is null || movement.Number < query.Before)
                         .Reverse(),
        ];
        StockMovement[] page = query.From is { } from ? [.. found.Where(movement => movement.Number >= from)] : [.. found.Take(50)];
        if(Gate is not null)
        {
            await Gate.Task;
        }

        return new StockMovementPage([.. page], page.Length < found.Length);
    }

    public Task<ErrorMessage?> SaveSettings(UndoSettings settings)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        if(Rejection is null)
        {
            Saved.Add(settings);
            Current.OnNext(settings);
        }

        return Task.FromResult(Rejection);
    }
}
