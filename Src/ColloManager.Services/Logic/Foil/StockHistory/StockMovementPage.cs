using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>Movements with the newest first.</summary>
public sealed record StockMovementPage(ImmutableList<StockMovement> Movements, bool HasOlder);
