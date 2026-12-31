using ColloManager.Services.Logic.Updates;

namespace CelloManager.Core.Logic.Updates;

/// <param name="Active">The version that the start script starts.</param>
/// <param name="Previous">The version that was active before.</param>
/// <param name="Pending">An installed version that has not been ready yet.</param>
/// <param name="LastUpdate">Result of the last update.</param>
public sealed record InstallationState(string Active, string? Previous = null, PendingUpdate? Pending = null, UpdateResult? LastUpdate = null);
