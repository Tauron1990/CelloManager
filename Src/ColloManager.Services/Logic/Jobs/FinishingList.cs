using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>
///     What happens to the sheets after laminating: the types that the options offer, or those that were selected for a part.
///     The type name is part of the stored data. The entries are never logged.
/// </summary>
/// <param name="Entries">The texts in their order.</param>
public sealed record FinishingList(ImmutableList<string> Entries)
{
    public const int MaxEntries = 30;

    public const int MaxEntryLength = 50;

    /// <summary>Number of entries that can be selected for one part.</summary>
    public const int MaxSelected = 10;

    public static FinishingList Empty { get; } = new([]);

    /// <summary>False if the list or an entry is missing in the JSON, which is null then in spite of its type.</summary>
    public bool IsComplete() => Entries is not null && Entries.TrueForAll(entry => entry is not null);

    /// <summary>Removes surrounding spaces.</summary>
    public FinishingList Normalize() => new(Entries.ConvertAll(entry => entry.Trim()));

    /// <summary>Returns the reason for the user why the options must not offer this list, or null if it is valid. It never contains an entry.</summary>
    public string? FindProblem()
        => Entries.Count > MaxEntries
            ? $"Die Liste hat höchstens {MaxEntries} Einträge."
            : FindEntryProblem(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Returns the reason for the user why a part must not have this selection, or null if it is valid. It never contains an
    ///     entry. Entries that the options do not offer are valid, because they may have been removed in the meantime.
    /// </summary>
    public string? FindSelectionProblem()
        => Entries.Count > MaxSelected
            ? $"Ein Teil hat höchstens {MaxSelected} Einträge."
            : FindEntryProblem(StringComparer.Ordinal);

    // The generated equality would compare the lists by reference.
    public bool Equals(FinishingList? other)
        => other is not null
        && (ReferenceEquals(Entries, other.Entries)
         || Entries is not null && other.Entries is not null && Entries.SequenceEqual(other.Entries, StringComparer.Ordinal));

    public override int GetHashCode()
    {
        HashCode hash = new();
        foreach (string entry in Entries ?? [])
        {
            hash.Add(entry, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }

    private string? FindEntryProblem(StringComparer comparer)
    {
        if(Entries.Exists(string.IsNullOrWhiteSpace))
        {
            return "Ein Eintrag ist leer.";
        }

        if(Entries.Select(JobRules.CheckFinishing).FirstOrDefault(problem => problem is not null) is { } invalid)
        {
            return invalid;
        }

        return Entries.Distinct(comparer).Count() == Entries.Count ? null : "Ein Eintrag ist doppelt vorhanden.";
    }
}
