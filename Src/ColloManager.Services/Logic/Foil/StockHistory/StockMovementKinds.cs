using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>Assigns every kind of movement to its group.</summary>
public static class StockMovementKinds
{
    public static StockMovementGroup GetGroup(this StockMovementKind kind)
        => kind switch
        {
            StockMovementKind.Withdrawal or StockMovementKind.ReversedWithdrawal or StockMovementKind.Return => StockMovementGroup.Consumption,
            StockMovementKind.Receipt or StockMovementKind.ReversedReceipt or StockMovementKind.Delivery => StockMovementGroup.Receipts,
            _ => StockMovementGroup.Corrections,
        };

    public static ImmutableArray<StockMovementKind> GetKinds(this StockMovementGroup group)
        => [.. Enum.GetValues<StockMovementKind>().Where(kind => kind.GetGroup() == group)];
}
