using System.Collections.Immutable;

namespace ColloManager.Services.Data;

public sealed record OrderedSpoolList(SpoolCategory Category, ImmutableList<OrderedSpool> Spools);