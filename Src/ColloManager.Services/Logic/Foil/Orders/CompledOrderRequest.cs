using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.Orders;

public sealed record CompledOrderRequest(PendingOrder Order, bool SkipApplying, ImmutableList<DeliveredSpool>? Delivered = null);