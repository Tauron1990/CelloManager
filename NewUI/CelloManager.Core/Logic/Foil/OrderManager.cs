using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;
using EntityId = ColloManager.Services.Data.EntityId;

namespace CelloManager.Core.Logic.Foil;

[Disposable]
public sealed partial class OrderManager : IOrderManager, IDisposable
{
    [Dispose]
    private readonly CompositeDisposable _disposer = new();
    
    private readonly ILogger<OrderManager> _logger;
    private readonly IObservableCache<PendingOrder, EntityId> _orders;
    private readonly SpoolRepository _repository;
    private readonly IObservableCache<SpoolData, EntityId> _spools;
    
    private readonly ReaderWriterLockSlim _lock = new();
    
    public OrderManager(SpoolRepository repository, ILogger<OrderManager> logger)
    {
        _repository = repository;
        _logger = logger;

        _orders = repository.Orders.AsObservableCache().DisposeWith(_disposer);
        _spools = repository.Spools.AsObservableCache().DisposeWith(_disposer);
        Orders = repository.Orders;

        CanOrder = repository.Spools.QueryWhenChanged().Select(q => q.Items).StartWith(Array.Empty<SpoolData>())
                             .CombineLatest
                              (
                                  repository.Orders.QueryWhenChanged().Select(q => q.Items.ToImmutableList()).StartWith(ImmutableList<PendingOrder>.Empty)
                              )
                             .Select(ValidateCanOrder);
    }

    public IObservable<bool> CanOrder { get; }

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders { get; }

    private bool ValidateCanOrder((IEnumerable<SpoolData>, ImmutableList<PendingOrder>) arg)
    {
        using IDisposable _ = _lock.EnterReadLockScope();
        (IEnumerable<SpoolData> data, ImmutableList<PendingOrder> orders) = arg;

        return data
              .Select(Selector)
              .Any(CanSpoolOrderd);

        SpoolData Selector(SpoolData spoolData)
            => orders.SelectMany(o => o.Spools)
                     .SelectMany(l => l.Spools)
                     .Where(os => os.SpoolId == spoolData.Id)
                     .Aggregate(
                          spoolData,
                          (spool, order) => spool with { Amount = spool.Amount + order.Amount });
    }

    public Task<PendingOrder> GetAll()
    {
        using IDisposable _ = _lock.EnterReadLockScope();
        return Task.FromResult(PendingOrder.New(_spools.Items, data => data.Amount));
    }

    public async Task<bool> PlaceOrder()
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        ImmutableList<SpoolData> toOrder =
        [
            .. _spools.Items
                      .OrderBy(sd => sd.Id)
                      .Select(
                           sd => sd with
                                 {
                                     Amount = sd.Amount + _orders.Items
                                                                 .SelectMany(o => o.Spools)
                                                                 .SelectMany(l => l.Spools)
                                                                 .Where(os => os.SpoolId == sd.Id)
                                                                 .Sum(os => os.Amount),
                                 })
                      .Where(CanSpoolOrderd),
        ];

        if (toOrder.Count == 0)
        {
            _logger.LogDebug(new EventId(3001, "OrderNotPlaced"), "No order was placed because no inventory items require ordering");
            return false;
        }

        await _repository.AddOrder(PendingOrder.New(toOrder, sd => sd.NeedAmount - sd.Amount)).ConfigureAwait(false);
        _logger.LogInformation(new EventId(3000, "OrderPlaced"), "Order added to the order cache for {SpoolCount} spools", toOrder.Count);

        return true;
    }

    private static bool CanSpoolOrderd(SpoolData spoolData)
    {
        return (int)spoolData.NeedAmount switch
        {
            0 => false,
            >= 10 => spoolData.NeedAmount - 4 > spoolData.Amount,
            >= 7 => spoolData.NeedAmount - 2 > spoolData.Amount,
            >= 3 => spoolData.NeedAmount - 1 > spoolData.Amount,
            _ => spoolData.Amount < spoolData.NeedAmount,
        };
    }

    public async Task CompledOrder(PendingOrder order, bool skipApplying)
    {
        using IDisposable _ = _lock.EnterWriteLockScope();
        
        if(! await _repository.Delete(order).ConfigureAwait(false))
        {
            return;    
        }
        
        if (!skipApplying)
        {
            foreach (OrderedSpool orderSpool in order.Spools.SelectMany(l => l.Spools))
            {
                Optional<SpoolData> data = _spools.Lookup(orderSpool.SpoolId);

                if (data.HasValue)
                {
                    await _repository.UpdateSpool(data.Value with { Amount = data.Value.Amount + orderSpool.Amount }).ConfigureAwait(false);
                }
                else
                {
                    await _repository.UpdateSpool(SpoolData.New(orderSpool.Name, orderSpool.Category, orderSpool.Amount, SpoolAmount.NotSet)).ConfigureAwait(false);
                }
            }
        }

        _logger.LogInformation(new EventId(3002, "OrderCompleted"), "Order completed in inventory cache for {SpoolCount} spools", order.Spools.SelectMany(l => l.Spools).Count());
    }
}