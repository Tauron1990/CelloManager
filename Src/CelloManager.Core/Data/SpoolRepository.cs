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
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.EntityFrameworkCore;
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

    private readonly IOperatorProvider<SpoolData> _spoolOperator = manager.CreateOperations<SpoolData, SpoolDataDb>(errorDispatcher, sdb => sdb.Spools, data => data.ToDatabase());
    [Dispose] private readonly SourceCache<SpoolData, EntityId> _spools = new(sd => sd.Id);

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
    ///     It receives the stored spool, if any, and returns the new state, or null to change nothing.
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

            if(changed.Id != id)
            {
                await Rename(id, current, changed).ConfigureAwait(false);
                return true;
            }

            await _spoolOperator.AddOrUpdate(_spools.Lookup, changed).ConfigureAwait(false);
            _spools.AddOrUpdate(changed);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    // Spool and orders are saved by one work item, so that an order never refers to a name that was not stored.
    private async Task Rename(EntityId oldId, Optional<SpoolData> old, SpoolData renamed)
    {
        PendingOrder[] changedOrders =
        [
            .. _orders.Items
                      .Select(order => (Old: order, New: order.RenameSpool(oldId, renamed)))
                      .Where(order => !ReferenceEquals(order.Old, order.New))
                      .Select(order => order.New),
        ];
        DatabaseWorkitem workItem = new(
            db =>
            {
                if(old.HasValue)
                {
                    db.Spools.Remove(old.Value.ToDatabase());
                }

                db.Spools.Add(renamed.ToDatabase());
                db.Orders.UpdateRange(changedOrders.Select(order => order.ToDatabase()));
                return Task.CompletedTask;
            },
            errorDispatcher.Send);

        await manager.RunItem(workItem).ConfigureAwait(false);

        _spools.Edit(update =>
                     {
                         update.RemoveKey(oldId);
                         update.AddOrUpdate(renamed);
                     });
        _orders.AddOrUpdate(changedOrders);
    }

    public async Task<Unit> UpdateSpool(SpoolData data)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _spoolOperator.AddOrUpdate(_spools.Lookup, data).ConfigureAwait(false);
            _spools.AddOrUpdate(data);

            return Unit.Default;
        }
        finally
        {
            _mutationGate.Release();
        }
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
            if(stored.HasValue && await _spoolOperator.Remove(stored.Value).ConfigureAwait(false))
            {
                _spools.RemoveKey(id);
                return true;
            }

            return false;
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
            DatabaseWorkitem workItem = new(
                async db => orderExists = await ApplyCompletion(db, order.Id, skipApplying, delivered, changedSpools).ConfigureAwait(false),
                errorDispatcher.Send);

            await manager.RunItem(workItem).ConfigureAwait(false);
            if(!orderExists)
            {
                return false;
            }

            _spools.AddOrUpdate(changedSpools);
            _orders.RemoveKey(order.Id);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    private static async Task<bool> ApplyCompletion(SpoolDataBase db, EntityId orderId, bool skipApplying, ImmutableList<DeliveredSpool>? delivered, List<SpoolData> changedSpools)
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

        Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> spoolAmounts = [];
        foreach (OrderedSpool orderedSpool in storedOrder.FromDatabase().Spools.SelectMany(list => list.Spools))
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

        foreach ((EntityId spoolId, (OrderedSpool orderedSpool, SpoolAmount amount)) in spoolAmounts)
        {
            if(existingSpools.TryGetValue(IdToString(spoolId), out SpoolDataDb? storedSpool))
            {
                SpoolData updatedSpool = storedSpool.FromDatabase() with { Amount = storedSpool.Amount + amount };
                db.Entry(storedSpool).CurrentValues.SetValues(updatedSpool.ToDatabase());
                changedSpools.Add(updatedSpool);
            }
            else
            {
                SpoolData newSpool = SpoolData.New(orderedSpool.Name, orderedSpool.Category, amount, SpoolAmount.NotSet);
                db.Spools.Add(newSpool.ToDatabase());
                changedSpools.Add(newSpool);
            }
        }

        return true;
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