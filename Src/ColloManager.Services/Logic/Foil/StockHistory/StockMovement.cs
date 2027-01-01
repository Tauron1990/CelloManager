using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>One recorded change of the stock.</summary>
/// <param name="Number">Rises with every booking and defines the order, because the clock of the server may be set back.</param>
/// <param name="Amount">The actual change with its sign.</param>
/// <param name="Stock">The stock after the change.</param>
public sealed record StockMovement(
    long Number,
    DateTimeOffset Time,
    EntityId SpoolId,
    SpoolName Name,
    SpoolCategory Category,
    StockMovementKind Kind,
    int Amount,
    int Stock);
