using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using DynamicData;
using Microsoft.Extensions.Logging;
using EntityId = ColloManager.Services.Data.EntityId;

namespace CelloManager.Core.Logic.Foil;

public sealed class OrderManager : IOrderManager
{
    private readonly ILogger<OrderManager> _logger;
    private readonly SpoolRepository _repository;
    private readonly IOrderLevelManager _levels;

    public OrderManager(SpoolRepository repository, IOrderLevelManager levels, ILogger<OrderManager> logger)
    {
        _repository = repository;
        _levels = levels;
        _logger = logger;

        Orders = repository.Orders;

        CanOrder = repository.Spools.QueryWhenChanged().Select(q => q.Items).StartWith()
                             .CombineLatest
                              (
                                  repository.Orders.QueryWhenChanged().Select(q => q.Items.ToImmutableList()).StartWith(ImmutableList<PendingOrder>.Empty),
                                  levels.Settings
                              )
                             .Select(ValidateCanOrder);
    }

    public IObservable<bool> CanOrder { get; }

    public IObservable<IChangeSet<PendingOrder, EntityId>> Orders { get; }

    public async Task<Maybe<PendingOrder>> PlaceOrder()
    {
        // Read before the repository is locked, because its callback cannot wait.
        OrderLevelSettings levels = await _levels.Settings.FirstAsync();
        PendingOrder? order = await _repository.TryAddOrder((spools, orders) => CreateOrder(spools, orders, levels)).ConfigureAwait(false);
        if(order is null)
        {
            _logger.LogDebug(new EventId(3001, "OrderNotPlaced"), "No order was placed because no inventory items require ordering");
            return Unit.Default;
        }

        _logger.LogInformation(new EventId(3000, "OrderPlaced"), "Order added to the order cache for {SpoolCount} spools", order.Spools.Sum(list => list.Spools.Count));
        return order;
    }

    public async Task<PendingOrder> PlaceCustomOrder(ImmutableList<OrderPosition> positions)
    {
        if(!OrderPosition.AreValid(positions))
        {
            throw new ArgumentException("The order contains no or invalid positions.", nameof(positions));
        }

        PendingOrder order = PendingOrder.New(
            positions.Select(position => SpoolData.New(position.Name, position.Category, position.Amount, SpoolAmount.NotSet)),
            spool => spool.Amount);
        await _repository.AddOrder(order).ConfigureAwait(false);

        _logger.LogInformation(new EventId(3003, "CustomOrderPlaced"), "Custom order added to the order cache with {PositionCount} positions", positions.Count);
        return order;
    }

    public async Task<ImmutableList<OrderPosition>> GetMissingPositions()
    {
        // Read before the repository is locked, because its callback cannot wait.
        OrderLevelSettings levels = await _levels.Settings.FirstAsync();
        return await _repository.Read(
            (spools, orders) => FindMissing(spools, orders, levels)
                               .Select(spool => new OrderPosition(spool.Name, spool.Category, GetMissingAmount(spool)))
                               .ToImmutableList()).ConfigureAwait(false);
    }

    public async Task<bool> CompledOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null)
    {
        if(!await _repository.CompleteOrder(order, skipApplying, delivered).ConfigureAwait(false))
        {
            return false;
        }

        _logger.LogInformation(new EventId(3002, "OrderCompleted"), "Order completed in inventory cache for {SpoolCount} spools", order.Spools.SelectMany(l => l.Spools).Count());
        return true;
    }

    private bool ValidateCanOrder((IEnumerable<SpoolData>, ImmutableList<PendingOrder>, OrderLevelSettings) arg)
    {
        (IEnumerable<SpoolData> data, ImmutableList<PendingOrder> orders, OrderLevelSettings levels) = arg;

        return data
              .Select(Selector)
              .Any(spool => levels.ShouldOrder(spool.NeedAmount, spool.Amount));

        SpoolData Selector(SpoolData spoolData)
            => orders.SelectMany(o => o.Spools)
                     .SelectMany(l => l.Spools)
                     .Where(os => os.SpoolId == spoolData.Id)
                     .Aggregate(
                          spoolData,
                          (spool, order) => spool with { Amount = spool.Amount + order.Amount });
    }

    private static PendingOrder? CreateOrder(IEnumerable<SpoolData> spools, IEnumerable<PendingOrder> orders, OrderLevelSettings levels)
    {
        ImmutableList<SpoolData> toOrder = FindMissing(spools, orders, levels);

        return toOrder.Count == 0 ? null : PendingOrder.New(toOrder, GetMissingAmount);
    }

    private static SpoolAmount GetMissingAmount(SpoolData spool) => spool.NeedAmount - spool.Amount;

    // The returned amounts include what is already ordered.
    private static ImmutableList<SpoolData> FindMissing(IEnumerable<SpoolData> spools, IEnumerable<PendingOrder> orders, OrderLevelSettings levels)
        =>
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
              .Where(spool => levels.ShouldOrder(spool.NeedAmount, spool.Amount)),
        ];
}