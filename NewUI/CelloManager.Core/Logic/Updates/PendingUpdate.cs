namespace CelloManager.Core.Logic.Updates;

/// <param name="Version">The version that waits for its first successful start.</param>
/// <param name="Since">Time of the switch in UTC; identifies the backup of this update.</param>
/// <param name="Failure">Set as soon as the version has failed, so that an interrupted way back is continued.</param>
public sealed record PendingUpdate(string Version, DateTimeOffset Since, string? Failure = null);
