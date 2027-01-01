using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>The input of a mail form.</summary>
/// <param name="Values">The values of the general fields.</param>
/// <param name="Positions">The positions, empty if the template has no position fields.</param>
public sealed record MailInput(ImmutableList<MailValue> Values, ImmutableList<MailPosition> Positions)
{
    /// <summary>False if a property was missing in the JSON, which makes it null in spite of its type.</summary>
    public bool IsComplete()
        => AreComplete(Values)
        && Positions is not null
        && Positions.TrueForAll(position => position is not null && AreComplete(position.Values));

    // Properties missing in the JSON are null in spite of their type.
    private static bool AreComplete(ImmutableList<MailValue>? values)
        => values is not null && values.TrueForAll(value => value is { Placeholder: not null, Value: not null });
}
