using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolPriceManager;

/// <summary>The known lengths of the rolls. A category without a valid length is missing.</summary>
/// <param name="Entries">At most one entry for each category, sorted by category.</param>
public sealed record RollLengthList(ImmutableList<RollLength> Entries)
{
    public static RollLengthList Empty { get; } = new([]);

    /// <summary>Takes the valid lengths; the prices do not matter.</summary>
    public static RollLengthList Create(IEnumerable<PriceDefinition> prices) => throw new NotImplementedException();

    /// <summary>Returns the length in meters, or null if it is unknown.</summary>
    public decimal? Find(SpoolCategory category) => throw new NotImplementedException();
}
