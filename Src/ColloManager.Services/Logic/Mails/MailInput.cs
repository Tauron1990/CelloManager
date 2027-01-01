using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>The input of a mail form.</summary>
/// <param name="Values">The values of the general fields.</param>
/// <param name="Positions">The positions, empty if the template has no position fields.</param>
public sealed record MailInput(ImmutableList<MailValue> Values, ImmutableList<MailPosition> Positions)
{
    /// <summary>False if a property was missing in the JSON, which makes it null in spite of its type.</summary>
    public bool IsComplete() => throw new NotImplementedException();
}
