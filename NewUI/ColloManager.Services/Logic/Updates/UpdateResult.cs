namespace ColloManager.Services.Logic.Updates;

/// <param name="Version">The version that was to be installed.</param>
/// <param name="Time">Time of the result in UTC.</param>
/// <param name="Failure">Why the previous version was started again; null after a successful update.</param>
public sealed record UpdateResult(string Version, DateTimeOffset Time, string? Failure = null);
