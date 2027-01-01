using System.Collections.Immutable;
using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Jobs;

/// <summary>
///     The job with a new version, which every attempt to save creates. The server saves only if the stored version is one
///     of <paramref name="BasedOn" />, and recognizes a repeated request by the new version.
/// </summary>
/// <param name="Job">The complete job. Times of completion are ignored.</param>
/// <param name="BasedOn">The version at the opening of the form and the versions of all earlier attempts from the same form, whose answers may have been lost.</param>
public sealed record SaveJobRequest(Job Job, ImmutableList<EntityId> BasedOn)
{
    /// <summary>False if properties are missing in the JSON.</summary>
    public bool IsComplete() => Job is not null && Job.IsComplete() && BasedOn is not null && BasedOn.TrueForAll(version => version.IsInitialized());
}
