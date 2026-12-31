using System.Collections.Immutable;
using ColloManager.Services.Data;
using DynamicData;

namespace ColloManager.Services.Logic.Foil.Orders;

public interface IOrderManager
{
    IObservable<bool> CanOrder { get; }
    IObservable<IChangeSet<PendingOrder, EntityId>> Orders { get; }

    /// <summary>Places an order for everything that is missing and returns it, or nothing if there is nothing to order.</summary>
    Task<Maybe<PendingOrder>> PlaceOrder();

    /// <summary>
    ///     Places an order for exactly the given positions, whatever is missing or already ordered. Foils that do not exist yet
    ///     are created by the delivery.
    /// </summary>
    /// <param name="positions">At least one position, every foil only once, amounts from 1 to 32766.</param>
    /// <exception cref="ArgumentException">The positions are invalid; nothing was ordered.</exception>
    Task<PendingOrder> PlaceCustomOrder(ImmutableList<OrderPosition> positions);

    /// <summary>Returns what <see cref="PlaceOrder" /> would order now, without ordering it.</summary>
    Task<ImmutableList<OrderPosition>> GetMissingPositions();

    /// <summary>
    ///     Completes an order and returns false if the order does not exist, for example because it was already completed.
    /// </summary>
    /// <param name="order">The order to complete.</param>
    /// <param name="skipApplying">Removes the order without booking anything.</param>
    /// <param name="delivered">
    ///     The amounts of the delivery note with exactly one entry per ordered spool, or null to book the ordered amounts.
    /// </param>
    Task<bool> CompledOrder(PendingOrder order, bool skipApplying, ImmutableList<DeliveredSpool>? delivered = null);
}