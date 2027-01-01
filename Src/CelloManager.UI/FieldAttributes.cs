using System.Collections.Frozen;

namespace CelloManager.UI;

/// <summary>Attributes for the <c>InputAttributes</c> of a field.</summary>
public static class FieldAttributes
{
    private const string SelectOnFocusName = "data-select-on-focus";

    /// <summary>
    ///     Lets <c>selectOnFocus.js</c> select the content on focus. Replaces <c>SelectAllOnFocus</c> of Flare: on the server
    ///     renderer its late answers move the focus back and forth between neighboring fields without end.
    /// </summary>
    public static IReadOnlyDictionary<string, object> SelectOnFocus { get; } = Create();

    /// <summary>The same for a field without a visible label.</summary>
    public static IReadOnlyDictionary<string, object> SelectOnFocusWithLabel(string label) => Create(("aria-label", label));

    private static FrozenDictionary<string, object> Create(params IEnumerable<(string Name, object Value)> others)
        => others.Append((SelectOnFocusName, true)).ToFrozenDictionary(pair => pair.Item1, pair => pair.Item2, StringComparer.Ordinal);
}
