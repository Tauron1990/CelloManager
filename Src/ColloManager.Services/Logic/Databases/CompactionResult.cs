using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Databases;

/// <param name="RunId">The id that the browser passed when it started the compaction.</param>
/// <param name="Gain">Bytes by which all databases together became smaller.</param>
/// <param name="Failures">The databases that stayed unchanged.</param>
public sealed record CompactionResult(EntityId RunId, long Gain, ImmutableList<CompactionFailure> Failures);
