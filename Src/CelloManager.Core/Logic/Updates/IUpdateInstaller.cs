using ColloManager.Services.Logic.Updates;

namespace CelloManager.Core.Logic.Updates;

public interface IUpdateInstaller
{
    /// <summary>Result of the last update, or null if there was none.</summary>
    UpdateResult? LastUpdate { get; }

    /// <summary>
    ///     Downloads, checks and unpacks the release and marks it as pending. The running version stays unchanged. Throws an
    ///     <see cref="UpdateException" /> with a message for the user and leaves nothing behind if it fails.
    /// </summary>
    Task Prepare(ReleaseInfo release, Action<UpdateStep, int> progress, CancellationToken cancellationToken);
}
