using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;
using EntityId = ColloManager.Services.Data.EntityId;

namespace CelloManager.Core.Logic.Foil;

[Disposable]
public sealed partial class OrderManager : IOrderManager, IDisposable
{
    [Dispose] private readonly CompositeDisposable _disposer = new();

    private readonly ILogger<OrderManager> _logger;
    private readonly SpoolRepository _repository;
    private readonly IObservableCache<SpoolData, EntityId> _spools;

    public OrderManager(SpoolRepository repository, ILogger<OrderManager> logger)
    {
        _repository = repository;
        _logger = logger;

        _spools = repository.Spools.AsObservableCache().DisposeWith(_disposer);
        Orders = repository.Orders;

        CanOrder = repository.Spools.QueryWhenChanged().Select(q => q.Items).StartWith()
                             .CombineLatest
                              (
                                  repository.Orders.QueryWhenChanged().Select(q => q.Items.ToImmutableList()).StartWith(ImmutableList<PendingOrder>.Empty)
                              )
                             .Select(ValidateCanOrder);
    }

    public IObservable<bool> CanOrder { get; }

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders { get; }

    public Task<PendingOrder> GetAll()
    {
        return Task.FromResult(PendingOrder.New(_spools.Items, data => data.Amount));
    }

    public async Task<bool> PlaceOrder()
    {
        PendingOrder? order = await _repository.TryAddOrder(CreateOrder).ConfigureAwait(false);
        if(order is null)
        {
            _logger.LogDebug(new EventId(3001, "OrderNotPlaced"), "No order was placed because no inventory items require ordering");
            return false;
        }

        _logger.LogInformation(new EventId(3000, "OrderPlaced"), "Order added to the order cache for {SpoolCount} spools", order.Spools.Sum(list => list.Spools.Count));
        return true;
    }

    public async Task<bool> CompledOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null)
    {
        if(delivered is not null)
        {
            throw new NotImplementedException();
        }

        if(!await _repository.CompleteOrder(order, skipApplying).ConfigureAwait(false))
        {
            return false;
        }

        _logger.LogInformation(new EventId(3002, "OrderCompleted"), "Order completed in inventory cache for {SpoolCount} spools", order.Spools.SelectMany(l => l.Spools).Count());
        return true;
    }

    private bool ValidateCanOrder((IEnumerable<SpoolData>, ImmutableList<PendingOrder>) arg)
    {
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

    private static PendingOrder? CreateOrder(IEnumerable<SpoolData> spools, IEnumerable<PendingOrder> orders)
    {
        ImmutableList<SpoolData> toOrder =
        [
            .. spools
              .OrderBy(sd => sd.Id)
              .Select(
                   sd => sd with
                         {
                             Amount = sd.Amount + orders
                                                 .SelectMany(o => o.Spools)
                                                 .SelectMany(l => l.Spools)
                                                 .Where(os => os.SpoolId == sd.Id)
                                                 .Sum(os => os.Amount),
                         })
              .Where(CanSpoolOrderd),
        ];

        return toOrder.Count == 0 ? null : PendingOrder.New(toOrder, sd => sd.NeedAmount - sd.Amount);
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
}