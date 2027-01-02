using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolPriceManager;

/// <summary>The known lengths of the rolls. A category without a valid length is missing.</summary>
/// <param name="Entries">At most one entry for each category, sorted by category.</param>
public sealed record RollLengthList(ImmutableList<RollLength> Entries)
{
    // Dividing by a length close to 0 would leave the range of decimal.
    private const decimal MinMeters = 0.001m;

    public static RollLengthList Empty { get; } = new([]);

    /// <summary>Takes the valid lengths; the prices do not matter.</summary>
    public static RollLengthList Create(IEnumerable<PriceDefinition> prices)
        => new(
            [
                .. prices.Select(price => new RollLength(SpoolCategory.From(price.Name.Value), (decimal)price.Lenght.Value))
                   .Where(length => length.Meters >= MinMeters)
                   .OrderBy(length => length.Category.Value, StringComparer.Ordinal),
            ]);

    /// <summary>Returns the length in meters, or null if it is unknown.</summary>
    public decimal? Find(SpoolCategory category) => Entries.Find(entry => entry.Category == category)?.Meters;

    // The generated equality would compare the lists by reference.
    public bool Equals(RollLengthList? other)
        => other is not null
        && (ReferenceEquals(Entries, other.Entries)
         || Entries is not null && other.Entries is not null && Entries.SequenceEqual(other.Entries));

    public override int GetHashCode()
    {
        HashCode hash = new();
        foreach (RollLength entry in Entries ?? [])
        {
            hash.Add(entry);
        }

        return hash.ToHashCode();
    }
}
