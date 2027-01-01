using System.Diagnostics.CodeAnalysis;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

/// <summary>A counted foil. Only the difference to the stock shown while counting is booked, which keeps later bookings.</summary>
public sealed record StockCorrection(EntityId Id, SpoolAmount Counted, SpoolAmount Shown)
{
    public const int MaxAmount = short.MaxValue - 1;

    /// <summary>Returns the stock after the correction within the allowed limits.</summary>
    public static int Apply(int current, int counted, int shown) => Math.Clamp(current + counted - shown, 0, MaxAmount);

    public static bool AreValid([NotNullWhen(true)] IReadOnlyCollection<StockCorrection?>? corrections)
        => corrections is { Count: > 0 }
        && corrections.All(IsValid)
        && corrections.Select(correction => correction!.Id).Distinct().Count() == corrections.Count;

    // Missing JSON properties leave the value objects uninitialized. NotSet (-1) is initialized but no amount.
    // Shown has no upper limit here, because deliveries may exceed it and the result is limited anyway.
    private static bool IsValid(StockCorrection? correction)
        => correction is not null
        && correction.Id.IsInitialized()
        && correction.Shown.IsInitialized()
        && correction.Shown.Value >= 0
        && correction.Counted.IsInitialized()
        && correction.Counted.Value is >= 0 and <= MaxAmount;
}
