using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Updates;

/// <param name="installation">The installation of the running program.</param>
/// <param name="databaseDirectory">Folder of the databases, whose backup needs space, too.</param>
/// <param name="source">Provides the ZIP.</param>
/// <param name="freeSpace">Returns the free bytes on the drive of a folder.</param>
/// <param name="timeProvider">Clock.</param>
/// <param name="logger">Receives problems of the clean-up.</param>
public sealed class UpdateInstaller(
    Installation installation,
    string databaseDirectory,
    IReleaseSource source,
    Func<string, long> freeSpace,
    TimeProvider timeProvider,
    ILogger<UpdateInstaller> logger) : IUpdateInstaller
{
    public UpdateResult? LastUpdate => throw new NotImplementedException();

    public Task Prepare(ReleaseInfo release, Action<UpdateStep, int> progress, CancellationToken cancellationToken) => throw new NotImplementedException();

    /// <summary>Removes leftovers and all versions except the running and the previous one. Problems are only logged.</summary>
    public Task CleanUp() => throw new NotImplementedException();
}
