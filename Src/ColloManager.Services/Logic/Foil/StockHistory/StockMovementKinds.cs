using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>Assigns every kind of movement to its group.</summary>
public static class StockMovementKinds
{
    public static StockMovementGroup GetGroup(this StockMovementKind kind) => throw new NotImplementedException();

    public static ImmutableArray<StockMovementKind> GetKinds(this StockMovementGroup group) => throw new NotImplementedException();
}
