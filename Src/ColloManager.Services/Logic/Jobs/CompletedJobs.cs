using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace ColloManager.Services.Logic.Jobs;

/// <param name="Jobs">The jobs completed last, the newest first.</param>
/// <param name="HasOlder">Whether there are more.</param>
public sealed record CompletedJobs(ImmutableList<Job> Jobs, [property: JsonRequired] bool HasOlder);
