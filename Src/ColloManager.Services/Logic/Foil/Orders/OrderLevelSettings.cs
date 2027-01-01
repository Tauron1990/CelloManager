using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>The order levels, shared by all foils and clients. The type name is part of the stored data.</summary>
public sealed record OrderLevelSettings(ImmutableList<OrderLevel> Levels)
{
    public const int MaxLevels = 20;

    public const int MaxValue = short.MaxValue - 1;

    public static OrderLevelSettings Default => throw new NotImplementedException();

    /// <summary>Returns the reason for the user why the levels must not be used, or null if they are valid.</summary>
    public string? FindProblem() => throw new NotImplementedException();

    /// <summary>Decides whether a foil is ordered. Requires valid levels; their order does not matter.</summary>
    /// <param name="need">The needed amount; 0 or less means that none is set.</param>
    /// <param name="available">The stock including everything that is already ordered.</param>
    public bool ShouldOrder(int need, int available) => throw new NotImplementedException();
}
