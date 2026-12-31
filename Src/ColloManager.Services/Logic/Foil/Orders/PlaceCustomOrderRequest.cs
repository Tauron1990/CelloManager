using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Foil.Orders;

public sealed record PlaceCustomOrderRequest(ImmutableList<OrderPosition> Positions);
