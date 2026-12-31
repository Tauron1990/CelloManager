using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Updates;

/// <param name="appVersion">Version of the running program.</param>
/// <param name="installation">The installation of the running program, or null outside of one.</param>
/// <param name="source">Provides the releases.</param>
/// <param name="installer">Installs a release.</param>
/// <param name="restart">Restarts the server.</param>
/// <param name="timeProvider">Clock.</param>
/// <param name="logger">Logger.</param>
public sealed class UpdateManager(
    Version appVersion,
    Installation? installation,
    IReleaseSource source,
    IUpdateInstaller installer,
    IServerRestart restart,
    TimeProvider timeProvider,
    ILogger<UpdateManager> logger) : IUpdateManager
{
    public IObservable<UpdateStatus> Status => throw new NotImplementedException();

    public Task Check() => throw new NotImplementedException();

    public Task<ErrorMessage?> Install() => throw new NotImplementedException();
}
