using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Mails;

/// <summary>The values of the position fields in one position.</summary>
public sealed record MailPosition(ImmutableList<MailValue> Values);
