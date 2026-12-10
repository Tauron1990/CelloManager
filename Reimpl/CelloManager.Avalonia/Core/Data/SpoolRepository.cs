using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading.Tasks;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SQLitePCL;

namespace CelloManager.Core.Data;

public sealed partial class SpoolRepository(ErrorDispatcher errorDispatcher, DataOperationManager manager, ILogger<SpoolRepository> logger) : IDisposable
{
    private readonly SourceCache<PendingOrder, EntityId> _orders = new(po => po.Id);
    private readonly SourceCache<PriceDefinition, EntityId> _priceses = new(pd => pd.Id);
    private readonly SourceCache<SpoolData, EntityId> _spools = new(sd => sd.Id);
    private readonly CompositeDisposable _subscriptions = new();

    public IObservable<SpoolAmount> SpoolCount => _spools.CountChanged.Select(c => new SpoolAmount(c));

    public IEnumerable<SpoolData> SpoolItems => _spools.Items;

    public IObservable<IChangeSet<SpoolData, EntityId>> Spools => _spools.Connect().ObserveOn(Scheduler.Default);

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders => _orders.Connect().ObserveOn(Scheduler.Default);

    public IObservable<IChangeSet<PriceDefinition, EntityId>> Prices => _priceses.Connect().ObserveOn(Scheduler.Default);

    public void Dispose()
    {
        _subscriptions.Dispose();
        _spools.Dispose();
        _orders.Dispose();
        _priceses.Dispose();
    }

    [LoggerMessage(EventId = 100, Message = "Initializing spool repository", Level = LogLevel.Information)]
    private partial void InitRepository();

    [LoggerMessage(EventId = 101, Message = "Spool repository loaded {SpoolCount} spools, {OrderCount} orders, and {PriceCount} price definitions", Level = LogLevel.Information)]
    private partial void RepositoryLoaded(int spoolCount, int orderCount, int priceCount);

    [LoggerMessage(EventId = 102, Message = "Queued a {EntityType} cache change for persistence", Level = LogLevel.Debug)]
    private partial void CacheChangeQueued(string entityType);

    public async Task Init()
    {
        Batteries_V2.Init();

        InitRepository();

        SpoolData[] spools = [.. await manager.Query(context => context.Spools, sel => sel.Select(d => d.FromDatabase())).ConfigureAwait(false)];
        PendingOrder[] orders = [.. await manager.Query(context => context.Orders, sel => sel.Select(d => d.FromDatabase())).ConfigureAwait(false)];
        PriceDefinition[] prices = [.. await manager.Query(context => context.Prices, sel => sel.Select(d => d.FromDatabase())).ConfigureAwait(false)];

        _spools.Edit(e =>
                     {
                         foreach (SpoolData spoolData in spools)
                         {
                             e.AddOrUpdate(spoolData);
                         }
                     });

        _orders.Edit(e =>
                     {
                         foreach (PendingOrder order in orders)
                         {
                             e.AddOrUpdate(order);
                         }
                     });

        _priceses.Edit(
            e =>
            {
                foreach (PriceDefinition price in prices)
                {
                    e.AddOrUpdate(price);
                }
            });

        RepositoryLoaded(spools.Length, orders.Length, prices.Length);

        CreateSavePipeLine(_spools, sdb => sdb.Spools, data => data.ToDatabase());
        CreateSavePipeLine(_orders, sdb => sdb.Orders, order => order.ToDatabase());
        CreateSavePipeLine(_priceses, sdb => sdb.Prices, definition => definition.ToDatabase());
    }

    private void CreateSavePipeLine<TData, TDatabase>(
        SourceCache<TData, EntityId> cache,
        Func<SpoolDataBase, DbSet<TDatabase>> setSelector,
        Func<TData, TDatabase> converter)
        where TData : IHasId
        where TDatabase : class
    {
        IObservable<IChangeSet<TData, EntityId>> data = cache.Connect();
        if (cache.Count != 0)
        {
            data = data.SkipInitial();
        }

        _subscriptions.Add(
            data
               .OnItemRemoved(r => EnqueueWorkItme(set => set.Remove(converter(r))))
               .OnItemAdded(a => EnqueueWorkItme(set => set.Add(converter(a))))
               .OnItemUpdated((u, _) => EnqueueWorkItme(set => set.Update(converter(u))))
               .Subscribe()
        );
        return;

        void EnqueueWorkItme(Action<DbSet<TDatabase>> op)
        {
            DatabaseWorkitem item = new(
                db =>
                {
                    DbSet<TDatabase> set = setSelector(db);
                    op(set);
                    return ValueTask.CompletedTask;
                },
                errorDispatcher.Send);
            manager.RunItem(item);
            CacheChangeQueued(typeof(TDatabase).Name);
        }
    }

    public Optional<PriceDefinition> TryFindPrice(PriceName name)
        => _priceses.Lookup(PriceDefinition.CreateId(name));

    public Optional<SpoolData> LookUp(SpoolName name, SpoolCategory category)
        => _spools.Lookup(SpoolData.CreateId(name, category));

    public Unit UpdateSpool(SpoolData data)
    {
        _spools.AddOrUpdate(data);
        return Unit.Default;
    }

    public void Edit(Action<ISourceUpdater<SpoolData, EntityId>> editor) => _spools.Edit(editor);

    public bool ValidateName([NotNullWhen(true)] SpoolName? name, [NotNullWhen(true)] SpoolCategory? category)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
        {
            return false;
        }

        EntityId id = SpoolData.CreateId(name, category);
        return !_spools.Keys.Contains(id);
    }

    public void AddOrder(PendingOrder order)
        => _orders.AddOrUpdate(order);

    public void Delete(SpoolData data) => _spools.Remove(data);

    public void Delete(PendingOrder order) => _orders.Remove(order);

    public void UpdatePrice(PriceDefinition? definition)
    {
        if (definition is null)
        {
            return;
        }

        if (_priceses.Lookup(definition.Id) is { HasValue: true, Value: var oldDefinition } && oldDefinition.Price == definition.Price && oldDefinition.Lenght == definition.Lenght)
        {
            return;
        }
        
        _priceses.AddOrUpdate(definition);
    }
}