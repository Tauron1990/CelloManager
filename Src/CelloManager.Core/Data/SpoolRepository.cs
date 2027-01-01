using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;
using SQLitePCL;

// ReSharper disable All

namespace CelloManager.Core.Data;

[Disposable]
public sealed partial class SpoolRepository([FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher, DataOperationManager manager, ILogger<SpoolRepository> logger, TimeProvider? timeProvider = null) : IDisposable
{
    [Dispose] private readonly SemaphoreSlim _mutationGate = new(1, 1);
    private readonly IOperatorProvider<PendingOrder> _orderOperator = manager.CreateOperations<PendingOrder, PendingOrderDb>(errorDispatcher, sdb => sdb.Orders, order => order.ToDatabase());
    [Dispose] private readonly SourceCache<PendingOrder, EntityId> _orders = new(po => po.Id);
    private readonly IOperatorProvider<PriceDefinition> _priceOperator = manager.CreateOperations<PriceDefinition, PriceDefinitionDb>(errorDispatcher, sdb => sdb.Prices, definition => definition.ToDatabase());
    [Dispose] private readonly SourceCache<PriceDefinition, EntityId> _priceses = new(pd => pd.Id);

    [Dispose] private readonly StockLedger _ledger = new(manager, timeProvider ?? TimeProvider.System);
    [Dispose] private readonly SourceCache<SpoolData, EntityId> _spools = new(sd => sd.Id);

    public StockLedger Ledger => _ledger;

    public IObservable<SpoolAmount> SpoolCount => _spools.CountChanged.ObserveOn(Scheduler.Default).Select(SpoolAmount.From);

    public IEnumerable<SpoolData> SpoolItems => _spools.Items;

    public IEnumerable<PriceDefinition> PriceItems => _priceses.Items;

    public IObservable<IChangeSet<SpoolData, EntityId>> Spools => _spools.Connect().ObserveOn(Scheduler.Default);

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders => _orders.Connect().ObserveOn(Scheduler.Default);

    public IObservable<IChangeSet<PriceDefinition, EntityId>> Prices => _priceses.Connect().ObserveOn(Scheduler.Default);


    [LoggerMessage(EventId = 100, Message = "Initializing spool repository", Level = LogLevel.Information)]
    private partial void InitRepository();

    [LoggerMessage(EventId = 101, Message = "Spool repository loaded {SpoolCount} spools, {OrderCount} orders, and {PriceCount} price definitions", Level = LogLevel.Information)]
    private partial void RepositoryLoaded(int spoolCount, int orderCount, int priceCount);

    public async Task Init()
    {
        Batteries_V2.Init();

        InitRepository();

        _spools.AddOrUpdate(await manager.Query(context => context.Spools, sel => sel.Select(d => d.FromDatabase())).ConfigureAwait(false));
        _orders.AddOrUpdate(await manager.Query(context => context.Orders, sel => sel.Select(d => d.FromDatabase())).ConfigureAwait(false));
        _priceses.AddOrUpdate(await manager.Query(context => context.Prices, sel => sel.Select(d => d.FromDatabase())).ConfigureAwait(false));

        await _ledger.Init(id => _spools.Lookup(id).HasValue).ConfigureAwait(false);

        RepositoryLoaded(_spools.Count, _orders.Count, _priceses.Count);
    }

    public Optional<PriceDefinition> TryFindPrice(PriceName name) => _priceses.Lookup(PriceDefinition.CreateId(name));

    public Optional<SpoolData> LookUp(SpoolName name, SpoolCategory category) => _spools.Lookup(SpoolData.CreateId(name, category));

    public Optional<SpoolData> LookUp(EntityId id) => _spools.Lookup(id);

    public Optional<PendingOrder> LookUpOrder(EntityId id) => _orders.Lookup(id);

    public bool ValidateName([NotNullWhen(true)] SpoolName? name, [NotNullWhen(true)] SpoolCategory? category)
    {
        if(string.IsNullOrWhiteSpace(name?.Value) || string.IsNullOrWhiteSpace(category?.Value))
        {
            return false;
        }

        EntityId id = SpoolData.CreateId(name, category);

        return !_spools.Keys.Contains(id);
    }

    /// <summary>
    ///     Changes, creates or renames one spool based on its current state as one atomic operation. Open orders follow a new
    ///     name.
    /// </summary>
    /// <remarks>
    ///     The callback runs inside the mutation gate and must not call mutating repository methods, which would deadlock.
    ///     It receives the stored spool, if any, and returns the new state, or null to change nothing. The kind applies to a
    ///     changed amount and to a new spool, except that a correction creates an initial stock.
    /// </remarks>
    public async Task<bool> ChangeSpool(EntityId id, StockMovementKind kind, Func<Optional<SpoolData>, SpoolData?> change)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            Optional<SpoolData> current = _spools.Lookup(id);
            if(change(current) is not { } changed)
            {
                return false;
            }

            StockMovementDb[] movements = CreateMovements(current, changed, kind);
            if(changed.Id != id)
            {
                await Rename(id, current, changed, movements).ConfigureAwait(false);
                return true;
            }

            await Store([changed], movements).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    // Spool and orders are saved by one work item, so that an order never refers to a name that was not stored.
    private async Task Rename(EntityId oldId, Optional<SpoolData> old, SpoolData renamed, StockMovementDb[] movements)
    {
        PendingOrder[] changedOrders =
        [
            .. _orders.Items
                      .Select(order => (Old: order, New: order.RenameSpool(oldId, renamed)))
                      .Where(order => !ReferenceEquals(order.Old, order.New))
                      .Select(order => order.New),
        ];
        DatabaseWorkitem workItem = new(
            async db =>
            {
                db.Spools.Add(renamed.ToDatabase());
                db.Orders.UpdateRange(changedOrders.Select(order => order.ToDatabase()));
                db.StockMovements.AddRange(movements);
                if(old.HasValue)
                {
                    db.Spools.Remove(old.Value.ToDatabase());
                    await SaveWithHistory(db, oldId, renamed).ConfigureAwait(false);
                }
            },
            errorDispatcher.Send);

        await manager.RunItem(workItem).ConfigureAwait(false);

        _spools.Edit(update =>
                     {
                         update.RemoveKey(oldId);
                         update.AddOrUpdate(renamed);
                     });
        _orders.AddOrUpdate(changedOrders);
        _ledger.Publish(movements, old.HasValue ? oldId : null, renamed);
    }

    // The history is renamed by a statement of its own and not by SaveChanges, so both need a common transaction.
    private static async Task SaveWithHistory(SpoolDataBase db, EntityId oldId, SpoolData renamed)
    {
        IDbContextTransaction transaction = await db.Database.BeginTransactionAsync().ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            await StockLedger.Rename(db, oldId, renamed).ConfigureAwait(false);
            await db.SaveChangesAsync().ConfigureAwait(false);
            await transaction.CommitAsync().ConfigureAwait(false);
        }
    }

    public async Task<Unit> UpdateSpool(SpoolData data)
    {
        await ChangeSpool(data.Id, StockMovementKind.Correction, _ => data).ConfigureAwait(false);
        return Unit.Default;
    }

    /// <summary>Withdraws, adds or returns one spool, or takes the latest opposite booking back. Does nothing if the stock does not allow it.</summary>
    public async Task<bool> BookSingle(EntityId id, StockMovementKind kind, TimeSpan undoWindow)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            Optional<SpoolData> current = _spools.Lookup(id);
            if(!current.HasValue || !CanBook(current.Value, kind))
            {
                return false;
            }

            int amount = kind == StockMovementKind.Withdrawal ? -1 : 1;
            SpoolData changed = current.Value with { Amount = current.Value.Amount + amount };
            StockMovementDb? movement = null;
            DatabaseWorkitem workItem = new(
                async db =>
                {
                    movement = await CreateSingle(db, changed, kind, amount, undoWindow).ConfigureAwait(false);
                    db.Spools.Update(changed.ToDatabase());
                    db.StockMovements.Add(movement);
                },
                errorDispatcher.Send);
            await manager.RunItem(workItem).ConfigureAwait(false);

            _spools.AddOrUpdate(changed);
            _ledger.Publish([movement!]);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    /// <summary>Books all corrections in one transaction. Returns false and books nothing if a spool does not exist.</summary>
    public async Task<bool> CorrectStock(IReadOnlyCollection<StockCorrection> corrections)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if(corrections.Any(correction => !_spools.Lookup(correction.Id).HasValue))
            {
                return false;
            }

            (SpoolData Changed, StockMovementDb[] Movements)[] changes =
            [
                .. corrections.Select(correction => Correct(_spools.Lookup(correction.Id).Value, correction))
                              .Where(change => change.Movements.Length > 0),
            ];
            if(changes.Length > 0)
            {
                await Store([.. changes.Select(change => change.Changed)], [.. changes.SelectMany(change => change.Movements)]).ConfigureAwait(false);
            }

            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    private (SpoolData Changed, StockMovementDb[] Movements) Correct(SpoolData current, StockCorrection correction)
    {
        SpoolData changed = current with { Amount = StockCorrection.Apply(current.Amount.Value, correction.Counted.Value, correction.Shown.Value) };
        return (changed, CreateMovements(current, changed, StockMovementKind.Correction));
    }

    private bool CanBook(SpoolData spool, StockMovementKind kind)
        => kind switch
        {
            StockMovementKind.Withdrawal => spool.Amount.CanDecrement,
            StockMovementKind.Receipt => spool.Amount.CanIncrement,
            StockMovementKind.Return => spool.Amount.CanIncrement && _ledger.GetConsumption(spool.Id) > 0,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only single spools can be booked."),
        };

    private async Task<StockMovementDb> CreateSingle(SpoolDataBase db, SpoolData changed, StockMovementKind kind, int amount, TimeSpan undoWindow)
    {
        // Returns have already used up the withdrawals if nothing is consumed; taking one back would make the consumption negative.
        (StockMovementKind Opposite, StockMovementKind Reversal)? undo = kind switch
        {
            StockMovementKind.Withdrawal => (StockMovementKind.Receipt, StockMovementKind.ReversedReceipt),
            StockMovementKind.Receipt when _ledger.GetConsumption(changed.Id) > 0 => (StockMovementKind.Withdrawal, StockMovementKind.ReversedWithdrawal),
            _ => null,
        };

        return undo is { } found && await _ledger.FindReversible(db, changed.Id, found.Opposite, undoWindow).ConfigureAwait(false) is { } reverses
            ? _ledger.CreateMovement(changed, found.Reversal, amount, reverses)
            : _ledger.CreateMovement(changed, kind, amount);
    }

    // Empty if the amount of an existing spool stays the same. A new spool is recorded even without stock.
    private StockMovementDb[] CreateMovements(Optional<SpoolData> current, SpoolData changed, StockMovementKind kind)
    {
        if(!current.HasValue)
        {
            return [_ledger.CreateMovement(changed, kind == StockMovementKind.Correction ? StockMovementKind.InitialStock : kind, changed.Amount.Value)];
        }

        int amount = changed.Amount.Value - current.Value.Amount.Value;
        return amount == 0 ? [] : [_ledger.CreateMovement(changed, kind, amount)];
    }

    // Must be called inside the mutation gate.
    private async Task Store(IReadOnlyCollection<SpoolData> changedSpools, IReadOnlyCollection<StockMovementDb> movements)
    {
        ILookup<bool, SpoolDataDb> spools = changedSpools.ToLookup(spool => _spools.Lookup(spool.Id).HasValue, spool => spool.ToDatabase());
        DatabaseWorkitem workItem = new(
            db =>
            {
                db.Spools.UpdateRange(spools[true]);
                db.Spools.AddRange(spools[false]);
                db.StockMovements.AddRange(movements);
                return Task.CompletedTask;
            },
            errorDispatcher.Send);
        await manager.RunItem(workItem).ConfigureAwait(false);

        _spools.AddOrUpdate(changedSpools);
        _ledger.Publish(movements);
    }

    public async Task AddOrder(PendingOrder order)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _orderOperator.AddOrUpdate(_orders.Lookup, order).ConfigureAwait(false);
            _orders.AddOrUpdate(order);
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    /// <summary>Creates and stores an order based on the current spools and orders as one atomic operation.</summary>
    /// <remarks>
    ///     The callback runs inside the mutation gate and must not call mutating repository methods, which would
    ///     deadlock.
    /// </remarks>
    public async Task<PendingOrder?> TryAddOrder(Func<IEnumerable<SpoolData>, IEnumerable<PendingOrder>, PendingOrder?> createOrder)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            PendingOrder? order = createOrder(_spools.Items, _orders.Items);
            if(order is null)
            {
                return null;
            }

            await _orderOperator.AddOrUpdate(_orders.Lookup, order).ConfigureAwait(false);
            _orders.AddOrUpdate(order);
            return order;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    /// <summary>Reads the current spools and orders as one consistent state.</summary>
    /// <remarks>
    ///     The callback runs inside the mutation gate, must not call mutating repository methods, which would deadlock,
    ///     and must not return a lazy sequence, which would be read outside the gate.
    /// </remarks>
    public async Task<TResult> Read<TResult>(Func<IEnumerable<SpoolData>, IEnumerable<PendingOrder>, TResult> read)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            return read(_spools.Items, _orders.Items);
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    public async Task<bool> Delete(EntityId id)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            Optional<SpoolData> stored = _spools.Lookup(id);
            if(!stored.HasValue)
            {
                return false;
            }

            StockMovementDb movement = _ledger.CreateMovement(stored.Value with { Amount = 0 }, StockMovementKind.Deletion, -stored.Value.Amount.Value);
            DatabaseWorkitem workItem = new(
                db =>
                {
                    db.Spools.Remove(stored.Value.ToDatabase());
                    db.StockMovements.Add(movement);
                    return Task.CompletedTask;
                },
                errorDispatcher.Send);
            await manager.RunItem(workItem).ConfigureAwait(false);

            _spools.RemoveKey(id);
            _ledger.Publish([movement]);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    public async Task<bool> Delete(PendingOrder order)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if(_orders.Keys.Contains(order.Id) && await _orderOperator.Remove(order).ConfigureAwait(false))
            {
                _orders.Remove(order);
                return true;
            }

            return false;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    public async Task<bool> CompleteOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            var orderExists = false;
            List<SpoolData> changedSpools = [];
            List<StockMovementDb> movements = [];
            DatabaseWorkitem workItem = new(
                async db =>
                {
                    orderExists = await ApplyCompletion(db, order.Id, skipApplying, delivered, changedSpools, movements).ConfigureAwait(false);
                    db.StockMovements.AddRange(movements);
                },
                errorDispatcher.Send);

            await manager.RunItem(workItem).ConfigureAwait(false);
            if(!orderExists)
            {
                return false;
            }

            _spools.AddOrUpdate(changedSpools);
            _orders.RemoveKey(order.Id);
            _ledger.Publish(movements);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    private async Task<bool> ApplyCompletion(SpoolDataBase db, EntityId orderId, bool skipApplying, ImmutableList<DeliveredSpool>? delivered, List<SpoolData> changedSpools, List<StockMovementDb> movements)
    {
        PendingOrderDb? storedOrder = await db.Orders
                                              .SingleOrDefaultAsync(candidate => candidate.Id == IdToString(orderId))
                                              .ConfigureAwait(false);
        if(storedOrder is null)
        {
            return false;
        }

        db.Orders.Remove(storedOrder);
        if(skipApplying)
        {
            return true;
        }

        Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> spoolAmounts = SumAmounts(storedOrder);
        if(delivered is not null)
        {
            ReplaceWithDelivered(spoolAmounts, delivered);
        }

        string[] spoolIds = [.. spoolAmounts.Keys.Select(IdToString)];
        List<SpoolDataDb> storedSpools = await db.Spools
                                                 .Where(candidate => spoolIds.Contains(candidate.Id))
                                                 .ToListAsync()
                                                 .ConfigureAwait(false);
        Dictionary<string, SpoolDataDb> existingSpools = storedSpools.ToDictionary(candidate => candidate.Id, StringComparer.Ordinal);
        BookDelivery(db, spoolAmounts, existingSpools, changedSpools, movements);

        return true;
    }

    private void BookDelivery(
        SpoolDataBase db, Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> spoolAmounts,
        Dictionary<string, SpoolDataDb> existingSpools, List<SpoolData> changedSpools, List<StockMovementDb> movements)
    {
        foreach ((EntityId spoolId, (OrderedSpool orderedSpool, SpoolAmount amount)) in spoolAmounts)
        {
            if(existingSpools.TryGetValue(IdToString(spoolId), out SpoolDataDb? storedSpool))
            {
                // Read before the entity changes, because the movement needs the previous amount.
                SpoolData previousSpool = storedSpool.FromDatabase();
                SpoolData updatedSpool = previousSpool with { Amount = storedSpool.Amount + amount };
                db.Entry(storedSpool).CurrentValues.SetValues(updatedSpool.ToDatabase());
                changedSpools.Add(updatedSpool);
                movements.AddRange(CreateMovements(previousSpool, updatedSpool, StockMovementKind.Delivery));
            }
            else
            {
                SpoolData newSpool = SpoolData.New(orderedSpool.Name, orderedSpool.Category, amount, SpoolAmount.NotSet);
                db.Spools.Add(newSpool.ToDatabase());
                changedSpools.Add(newSpool);
                movements.AddRange(CreateMovements(Optional.None<SpoolData>(), newSpool, StockMovementKind.Delivery));
            }
        }
    }

    private static Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> SumAmounts(PendingOrderDb order)
    {
        Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> spoolAmounts = [];
        foreach (OrderedSpool orderedSpool in order.FromDatabase().Spools.SelectMany(list => list.Spools))
        {
            if(spoolAmounts.TryGetValue(orderedSpool.SpoolId, out (OrderedSpool Spool, SpoolAmount Amount) current))
            {
                spoolAmounts[orderedSpool.SpoolId] = (current.Spool, current.Amount + orderedSpool.Amount);
            }
            else
            {
                spoolAmounts.Add(orderedSpool.SpoolId, (orderedSpool, orderedSpool.Amount));
            }
        }

        return spoolAmounts;
    }

    // Throwing inside the work item keeps the order, because nothing has been saved yet.
    private static void ReplaceWithDelivered(Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> spoolAmounts, ImmutableList<DeliveredSpool> delivered)
    {
        if(delivered.Count != spoolAmounts.Count || !spoolAmounts.Keys.ToHashSet().SetEquals(delivered.Select(spool => spool.SpoolId)))
        {
            throw new ArgumentException("The delivery must contain every ordered spool exactly once.", nameof(delivered));
        }

        foreach (DeliveredSpool spool in delivered)
        {
            if(spool.Amount > 0)
            {
                spoolAmounts[spool.SpoolId] = (spoolAmounts[spool.SpoolId].Spool, spool.Amount);
            }
            else
            {
                // Booking 0 would create a deleted spool again.
                spoolAmounts.Remove(spool.SpoolId);
            }
        }
    }

    private static string IdToString(EntityId id) => id.Value.ToString("D", CultureInfo.InvariantCulture);

    public async Task UpdatePrice(PriceDefinition? definition)
    {
        if(definition is null)
        {
            return;
        }

        // The id is supplied by clients. A second definition with the same name would break the price calculation.
        definition = definition with { Id = PriceDefinition.CreateId(definition.Name) };

        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if(_priceses.Lookup(definition.Id) is { HasValue: true, Value: var oldDefinition } && oldDefinition.Price == definition.Price && oldDefinition.Lenght == definition.Lenght)
            {
                return;
            }

            await _priceOperator.AddOrUpdate(_priceses.Lookup, definition).ConfigureAwait(false);
            _priceses.AddOrUpdate(definition);
        }
        finally
        {
            _mutationGate.Release();
        }
    }
}