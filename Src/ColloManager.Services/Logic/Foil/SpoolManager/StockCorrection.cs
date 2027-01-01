using System.Diagnostics.CodeAnalysis;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

/// <summary>A counted foil. Only the difference to the stock shown while counting is booked, which keeps later bookings.</summary>
public sealed record StockCorrection(EntityId Id, SpoolAmount Counted, SpoolAmount Shown)
{
    public const int MaxAmount = short.MaxValue - 1;

    /// <summary>Returns the stock after the correction within the allowed limits.</summary>
    public static int Apply(int current, int counted, int shown) => throw new NotImplementedException();

    public static bool AreValid([NotNullWhen(true)] IReadOnlyCollection<StockCorrection?>? corrections) => throw new NotImplementedException();
}
