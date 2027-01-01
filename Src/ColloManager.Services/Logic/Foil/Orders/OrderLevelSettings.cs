using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>The order levels, shared by all foils and clients. The type name is part of the stored data.</summary>
public sealed record OrderLevelSettings(ImmutableList<OrderLevel> Levels)
{
    public const int MaxLevels = 20;

    public const int MaxValue = short.MaxValue - 1;

    public static OrderLevelSettings Default { get; }
        = new([new OrderLevel(1, 1), new OrderLevel(3, 2), new OrderLevel(7, 3), new OrderLevel(10, 5)]);

    /// <summary>Returns the reason for the user why the levels must not be used, or null if they are valid.</summary>
    public string? FindProblem()
    {
        // Properties missing in the JSON are null in spite of their type.
        if(Levels is null || Levels.Any(level => level is null) || Levels.All(level => level.MinNeed != 1))
        {
            return "Die Stufe ab Bedarf 1 fehlt.";
        }

        if(Levels.Count > MaxLevels)
        {
            return $"Es sind höchstens {MaxLevels} Stufen erlaubt.";
        }

        if(Levels.Any(level => level.MinNeed is < 1 or > MaxValue || level.Missing is < 1 or > MaxValue))
        {
            return $"Jeder Wert muss zwischen 1 und {MaxValue} liegen.";
        }

        return Levels.DistinctBy(level => level.MinNeed).Count() < Levels.Count
            ? "Jedes „Ab Bedarf“ darf nur einmal vorkommen."
            : null;
    }

    /// <summary>Decides whether a foil is ordered. Requires valid levels; their order does not matter.</summary>
    /// <param name="need">The needed amount; 0 or less means that none is set.</param>
    /// <param name="available">The stock including everything that is already ordered.</param>
    public bool ShouldOrder(int need, int available)
        => need > 0
        && Levels.Where(level => level.MinNeed <= need).MaxBy(level => level.MinNeed) is { } reached
        && need - available >= Math.Min(reached.Missing, need);

    // The generated equality would compare only the references of the lists.
    public bool Equals(OrderLevelSettings? other) => other is not null && Levels.SequenceEqual(other.Levels);

    public override int GetHashCode() => Levels.Aggregate(0, HashCode.Combine);
}
