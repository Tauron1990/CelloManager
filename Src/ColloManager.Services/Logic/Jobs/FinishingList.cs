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
    public bool IsComplete() => throw new NotImplementedException();

    /// <summary>Removes surrounding spaces.</summary>
    public FinishingList Normalize() => throw new NotImplementedException();

    /// <summary>Returns the reason for the user why the options must not offer this list, or null if it is valid. It never contains an entry.</summary>
    public string? FindProblem() => throw new NotImplementedException();

    /// <summary>
    ///     Returns the reason for the user why a part must not have this selection, or null if it is valid. It never contains an
    ///     entry. Entries that the options do not offer are valid, because they may have been removed in the meantime.
    /// </summary>
    public string? FindSelectionProblem() => throw new NotImplementedException();
}
