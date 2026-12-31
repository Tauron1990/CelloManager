using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Confirms the first start of a new version as soon as the web server listens, and removes old versions.</summary>
/// <param name="installation">The installation of the running program, or null outside of one.</param>
/// <param name="isFirstStart">Whether the supervisor waits for the confirmation of this version.</param>
/// <param name="installer">Removes old versions; null outside of an installation.</param>
/// <param name="manager">Shows the result of the update; null outside of an installation.</param>
/// <param name="timeProvider">Clock.</param>
/// <param name="logger">Logger.</param>
public sealed class InstallationStartUp(
    Installation? installation,
    bool isFirstStart,
    UpdateInstaller? installer,
    UpdateManager? manager,
    TimeProvider timeProvider,
    ILogger<InstallationStartUp> logger) : IHostedLifecycleService
{
    private volatile bool _isReady = !isFirstStart;

    /// <summary>False until the first start is confirmed; no request may be accepted before.</summary>
    public bool IsReady => _isReady;

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        if(installation is null || installer is null) return;

        if(isFirstStart)
        {
            UpdateStartup.Confirm(installation, new InstallationStateFile(installation.RootDirectory), timeProvider.GetUtcNow());
            manager?.RefreshLastUpdate();
            _isReady = true;
            logger.LogInformation(new EventId(7000, "UpdateConfirmed"), "Version {Version} is ready for the first time", installation.Version);
        }

        await installer.CleanUp().ConfigureAwait(false);
    }

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
