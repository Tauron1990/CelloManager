using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>Selects movements of the whole history; a missing value does not restrict the result.</summary>
/// <param name="Before">Returns the page of older movements that follows this number.</param>
/// <param name="From">Returns all movements since this number instead of one page.</param>
public sealed record StockMovementQuery(EntityId? Foil = null, StockMovementGroup? Group = null, long? Before = null, long? From = null)
{
    public const int PageSize = 50;
}
