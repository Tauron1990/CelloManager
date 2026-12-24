using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;
using SQLitePCL;

namespace CelloManager.Core.Data;

[Disposable]
public sealed partial class SpoolRepository(ErrorDispatcher errorDispatcher, DataOperationManager manager, ILogger<SpoolRepository> logger) : IDisposable
{
    [Dispose]
    private readonly SourceCache<PendingOrder, EntityId> _orders = new(po => po.Id);
    [Dispose]
    private readonly SourceCache<PriceDefinition, EntityId> _priceses = new(pd => pd.Id);
    [Dispose]
    private readonly SourceCache<SpoolData, EntityId> _spools = new(sd => sd.Id);
    [Dispose]
    private readonly ReaderWriterLockSlim _lock = new();
    
    private readonly IOperatorProvider<SpoolData> _spoolOperator = manager.CreateOperations<SpoolData, SpoolDataDb>(errorDispatcher, sdb => sdb.Spools, data => data.ToDatabase());
    private readonly IOperatorProvider<PendingOrder> _orderOperator = manager.CreateOperations<PendingOrder, PendingOrderDb>(errorDispatcher, sdb => sdb.Orders, order => order.ToDatabase());
    private readonly IOperatorProvider<PriceDefinition> _priceOperator = manager.CreateOperations<PriceDefinition, PriceDefinitionDb>(errorDispatcher, sdb => sdb.Prices, definition => definition.ToDatabase());

    public IObservable<SpoolAmount> SpoolCount => _spools.CountChanged.ObserveOn(Scheduler.Default).Select(SpoolAmount.From);

    public IEnumerable<SpoolData> SpoolItems => _spools.Items;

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

    public Optional<PriceDefinition> TryFindPrice(PriceName name)
    {
        using IDisposable _ = _lock.EnterReadLockScope();
        return _priceses.Lookup(PriceDefinition.CreateId(name));
    }

    public Optional<SpoolData> LookUp(SpoolName name, SpoolCategory category)
    {
        using IDisposable _ = _lock.EnterReadLockScope();
        return _spools.Lookup(SpoolData.CreateId(name, category));
    }

    public Optional<SpoolData> LookUp(EntityId id)
    {
        using IDisposable _ = _lock.EnterReadLockScope();
        return _spools.Lookup(id);
    }

    public bool ValidateName([NotNullWhen(true)] SpoolName? name, [NotNullWhen(true)] SpoolCategory? category)
    {
        if (string.IsNullOrWhiteSpace(name?.Value) || string.IsNullOrWhiteSpace(category?.Value))
        {
            return false;
        }

        EntityId id = SpoolData.CreateId(name, category);
        
        using IDisposable _ = _lock.EnterReadLockScope();
        return !_spools.Keys.Contains(id);
    }

    public async Task Replace(SpoolData old, SpoolData newData)
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        await _spoolOperator.Replace(old, newData).ConfigureAwait(false);
        
        _spools.Edit(update =>
                     {
                         update.Remove(old);
                         update.AddOrUpdate(newData);
                     });
    }
    
    public async Task<Unit> UpdateSpool(SpoolData data)
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        
        await _spoolOperator.AddOrUpdate(_spools.Lookup, data).ConfigureAwait(false);
        _spools.AddOrUpdate(data);
        
        return Unit.Default;
    }
    
    public async Task AddOrder(PendingOrder order)
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        
        await _orderOperator.AddOrUpdate(_orders.Lookup, order).ConfigureAwait(false);
        _orders.AddOrUpdate(order);
    }

    public async Task<bool> Delete(SpoolData data)
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        if (_spools.Keys.Contains(data.Id))
        {
            await _spoolOperator.Remove(data).ConfigureAwait(false);
            _spools.Remove(data);
            return true;
        }

        return false;
    }

    public async Task<bool> Delete(PendingOrder order)
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        
        bool isIn = _orders.Keys.Contains(order.Id);
        if (isIn)
        {
            await _orderOperator.Remove(order).ConfigureAwait(false);
            _orders.Remove(order);
        }

        return isIn;
    }

    public async Task UpdatePrice(PriceDefinition? definition)
    {
        if (definition is null)
        {
            return;
        }

        using IDisposable _ = _lock.EnterWriteLockScope();
        if (_priceses.Lookup(definition.Id) is { HasValue: true, Value: var oldDefinition } && oldDefinition.Price == definition.Price && oldDefinition.Lenght == definition.Lenght)
        {
            return;
        }
        
        await _priceOperator.AddOrUpdate(_priceses.Lookup, definition).ConfigureAwait(false);
        _priceses.AddOrUpdate(definition);
    }
}