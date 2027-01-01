using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Jobs;

/// <param name="Open">All open jobs, unsorted.</param>
/// <param name="CompletedVersion">Changes whenever the completed jobs may have changed, which are only loaded page by page.</param>
public sealed record JobList(ImmutableList<Job> Open, EntityId CompletedVersion);
