using System.Collections.Immutable;

namespace CelloManager.Core.Data;

public sealed record OrderedSpoolList(SpoolCategory Category, ImmutableList<OrderedSpool> Spools);