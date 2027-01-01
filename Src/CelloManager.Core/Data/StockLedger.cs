using System.Globalization;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.EntityFrameworkCore;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.Core.Data;

/// <summary>Creates and reads the movements of the stock. Only the spool repository writes them, inside its mutation gate.</summary>
[Disposable]
public sealed partial class StockLedger(DataOperationManager manager, TimeProvider timeProvider) : IDisposable
{
    [Dispose] private readonly SourceCache<StockHistoryFoil, EntityId> _foils = new(foil => foil.Id);

    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => _foils.Connect().ObserveOn(Scheduler.Default);

    /// <summary>Reads the movements from the database, because the unlimited history is not kept in memory.</summary>
    public async Task<StockMovementPage> GetMovements(StockMovementQuery query)
    {
        List<StockMovementDb> rows = [];
        var hasOlder = false;
        DatabaseWorkitem workItem = new(
            async db =>
            {
                IQueryable<StockMovementDb> movements = Filter(db.StockMovements.AsNoTracking(), query).OrderByDescending(movement => movement.Number);
                if(query.From is { } from)
                {
                    rows = await movements.Where(movement => movement.Number >= from).ToListAsync().ConfigureAwait(false);
                    hasOlder = await movements.AnyAsync(movement => movement.Number < from).ConfigureAwait(false);
                    return;
                }

                rows = await movements.Take(StockMovementQuery.PageSize + 1).ToListAsync().ConfigureAwait(false);
                hasOlder = rows.Count > StockMovementQuery.PageSize;
            },
            _ => { });
        await manager.RunItem(workItem).ConfigureAwait(false);

        IEnumerable<StockMovementDb> page = query.From is null ? rows.Take(StockMovementQuery.PageSize) : rows;
        return new StockMovementPage([.. page.Select(movement => movement.FromDatabase())], hasOlder);
    }

    /// <summary>Reads the totals of all foils. Must run after the spools were loaded.</summary>
    internal async Task Init(Func<EntityId, bool> exists)
    {
        int[] consumption = GetNumbers(StockMovementGroup.Consumption);
        var totals = await manager.Query(
                                       db => db.StockMovements,
                                       movements => movements.GroupBy(movement => movement.SpoolId)
                                                             .Select(group => new
                                                                              {
                                                                                  Last = group.Max(movement => movement.Number),
                                                                                  Consumption = -group.Sum(movement => consumption.Contains(movement.Kind) ? movement.Amount : 0),
                                                                              }))
                                  .ConfigureAwait(false);
        Dictionary<long, int> consumptions = totals.ToDictionary(total => total.Last, total => total.Consumption);

        // The latest movement of a foil has its current name; a rename changes all of them.
        IEnumerable<StockMovementDb> latest = await manager.Query(
                                                                db => db.StockMovements,
                                                                movements => movements.Where(movement => movements.GroupBy(other => other.SpoolId)
                                                                                                                  .Select(group => group.Max(other => other.Number))
                                                                                                                  .Contains(movement.Number)))
                                                           .ConfigureAwait(false);

        _foils.AddOrUpdate(latest.Select(row => row.FromDatabase())
                                 .Select(movement => new StockHistoryFoil(movement.SpoolId, movement.Name, movement.Category, !exists(movement.SpoolId), consumptions[movement.Number], movement.Number)));
    }

    internal int GetConsumption(EntityId spool)
    {
        Optional<StockHistoryFoil> foil = _foils.Lookup(spool);
        return foil.HasValue ? foil.Value.Consumption : 0;
    }

    internal StockMovementDb CreateMovement(SpoolData changed, StockMovementKind kind, int amount, long? reverses = null)
        => new()
           {
               Time = timeProvider.GetUtcNow(),
               SpoolId = IdToString(changed.Id),
               Name = changed.Name.Value,
               Category = changed.Category.Value,
               Kind = (int)kind,
               Amount = amount,
               Stock = changed.Amount.Value,
               Reverses = reverses,
           };

    /// <summary>Returns the number of the latest booking of this kind that is not taken back yet, if it is recent enough.</summary>
    internal async Task<long?> FindReversible(SpoolDataBase db, EntityId spool, StockMovementKind kind, TimeSpan window)
    {
        if(window <= TimeSpan.Zero)
        {
            return null;
        }

        string id = IdToString(spool);
        StockMovementDb? latest = await db.StockMovements.AsNoTracking()
                                          .Where(movement => movement.SpoolId == id && movement.Kind == (int)kind)
                                          .Where(movement => !db.StockMovements.Any(other => other.Reverses == movement.Number))
                                          .OrderByDescending(movement => movement.Number)
                                          .FirstOrDefaultAsync()
                                          .ConfigureAwait(false);

        // After the clock was set back, a booking seems to lie in the future; its real age is unknown then.
        return latest is not null && (timeProvider.GetUtcNow() - latest.Time).Duration() <= window ? latest.Number : null;
    }

    /// <summary>Gives all movements of the foil the new name. Needs a transaction of the caller, because it is executed immediately.</summary>
    internal static Task Rename(SpoolDataBase db, EntityId oldId, SpoolData renamed)
    {
        string id = IdToString(oldId);
        string newId = IdToString(renamed.Id);
        string name = renamed.Name.Value;
        string category = renamed.Category.Value;

        // The movements of an earlier foil with the new name already have exactly this name, because the id depends on it.
        return db.StockMovements.Where(movement => movement.SpoolId == id)
                 .ExecuteUpdateAsync(update => update.SetProperty(movement => movement.SpoolId, newId)
                                                     .SetProperty(movement => movement.Name, name)
                                                     .SetProperty(movement => movement.Category, category));
    }

    /// <summary>Takes over a rename and stored movements. Must be called after the work item has succeeded.</summary>
    internal void Publish(IEnumerable<StockMovementDb> stored, EntityId? oldId = null, SpoolData? renamed = null)
        => _foils.Edit(update =>
                       {
                           if(oldId is { } old && renamed is not null)
                           {
                               Merge(update, old, renamed);
                           }

                           foreach (StockMovement movement in stored.Select(row => row.FromDatabase()))
                           {
                               Optional<StockHistoryFoil> foil = update.Lookup(movement.SpoolId);
                               int consumption = foil.HasValue ? foil.Value.Consumption : 0;
                               int consumed = movement.Kind.GetGroup() == StockMovementGroup.Consumption ? -movement.Amount : 0;
                               update.AddOrUpdate(new StockHistoryFoil(movement.SpoolId, movement.Name, movement.Category, movement.Kind == StockMovementKind.Deletion, consumption + consumed, movement.Number));
                           }
                       });

    private static void Merge(ISourceUpdater<StockHistoryFoil, EntityId> update, EntityId oldId, SpoolData renamed)
    {
        Optional<StockHistoryFoil> moved = update.Lookup(oldId);
        if(!moved.HasValue)
        {
            return;
        }

        Optional<StockHistoryFoil> earlier = update.Lookup(renamed.Id);
        update.RemoveKey(oldId);
        update.AddOrUpdate(new StockHistoryFoil(
                               renamed.Id,
                               renamed.Name,
                               renamed.Category,
                               IsDeleted: false,
                               moved.Value.Consumption + (earlier.HasValue ? earlier.Value.Consumption : 0),
                               Math.Max(moved.Value.LastMovement, earlier.HasValue ? earlier.Value.LastMovement : 0)));
    }

    private static IQueryable<StockMovementDb> Filter(IQueryable<StockMovementDb> movements, StockMovementQuery query)
    {
        if(query.Foil is { } foil)
        {
            string id = IdToString(foil);
            movements = movements.Where(movement => movement.SpoolId == id);
        }

        if(query.Group is { } group)
        {
            int[] kinds = GetNumbers(group);
            movements = movements.Where(movement => kinds.Contains(movement.Kind));
        }

        return query.Before is { } before ? movements.Where(movement => movement.Number < before) : movements;
    }

    private static int[] GetNumbers(StockMovementGroup group) => [.. group.GetKinds().Select(kind => (int)kind)];

    private static string IdToString(EntityId id) => id.Value.ToString("D", CultureInfo.InvariantCulture);
}
