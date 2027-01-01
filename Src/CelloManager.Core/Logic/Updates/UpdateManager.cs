using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Updates;

/// <param name="appVersion">Version of the running program.</param>
/// <param name="installation">The installation of the running program, or null outside of one.</param>
/// <param name="platform">System of the server.</param>
/// <param name="source">Provides the releases.</param>
/// <param name="installer">Installs a release.</param>
/// <param name="restart">Restarts the server.</param>
/// <param name="backgroundWork">Learns about a running installation.</param>
/// <param name="timeProvider">Clock.</param>
/// <param name="logger">Logger.</param>
/// <param name="isEnabled">Whether this server may ask for releases and install them.</param>
public sealed class UpdateManager(
    Version appVersion,
    Installation? installation,
    ServerPlatform platform,
    IReleaseSource source,
    IUpdateInstaller installer,
    IServerRestart restart,
    BackgroundWork backgroundWork,
    TimeProvider timeProvider,
    ILogger<UpdateManager> logger,
    bool isEnabled = true) : IUpdateManager
{
    private const string ErrorName = "Aktualisierung";
    private const string DisabledText = "Die Aktualisierung ist auf diesem Server abgeschaltet.";

    private static readonly TimeSpan CheckLimit = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RestartDelay = TimeSpan.FromSeconds(1);

    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _checkGate = new(1, 1);
    private readonly BehaviorSubject<UpdateStatus> _status = new(
        new UpdateStatus(
            appVersion.ToString(3),
            Obstacle: GetObstacle(installation, null),
            InstallError: isEnabled ? null : DisabledText, // The only text that every client shows unchanged without a release.
            LastUpdate: installer.LastUpdate,
            StartScriptName: platform.StartScriptName));

    private DateTimeOffset? _lastCheck;
    private ReleaseInfo? _release;
    private bool _isInstalling;

    // Delivered on other threads, so that a slow browser never blocks the update.
    public IObservable<UpdateStatus> Status => _status.DistinctUntilChanged().ObserveOn(Scheduler.Default);

    public async Task Check()
    {
        if(!isEnabled) return;

        await _checkGate.WaitAsync().ConfigureAwait(false);
        try
        {
            // The absolute difference keeps a corrected clock from blocking the checks.
            DateTimeOffset now = timeProvider.GetUtcNow();
            if(_lastCheck is { } last && (now - last).Duration() < CheckLimit) return;

            _lastCheck = now;
            await RequestLatest(now).ConfigureAwait(false);
        }
        finally
        {
            _checkGate.Release();
        }
    }

    public Task<ErrorMessage?> Install()
    {
        lock (_lock)
        {
            if(_isInstalling) return Task.FromResult<ErrorMessage?>(null);

            if(GetProblem() is { } problem) return Task.FromResult<ErrorMessage?>(new ErrorMessage(ErrorName, problem));

            ReleaseInfo release = _release!;
            _isInstalling = true;
            _status.OnNext(_status.Value with { Step = UpdateStep.Downloading, Progress = 0, InstallError = null });
            IDisposable work = backgroundWork.Begin(BackgroundWorkKind.Update);
            _ = Task.Run(() => Run(release, work));
            return Task.FromResult<ErrorMessage?>(null);
        }
    }

    /// <summary>Called after the first start is confirmed, because the result is stored later than this object is created.</summary>
    public void RefreshLastUpdate() => Change(status => status with { LastUpdate = installer.LastUpdate });

    private static UpdateObstacle GetObstacle(Installation? installation, ReleaseInfo? release)
    {
        if(installation is not { StartScript: > 0 }) return UpdateObstacle.NotStartedByScript;

        return release?.StartScript > installation.StartScript ? UpdateObstacle.StartScriptOutdated : UpdateObstacle.None;
    }

    private string? GetProblem()
    {
        if(!isEnabled) return DisabledText;

        if(_release is null) return "Es ist keine neue Version verfügbar.";

        return _status.Value.Obstacle switch
        {
            UpdateObstacle.None => null,
            UpdateObstacle.StartScriptOutdated => "Die neue Version braucht ein neueres Startskript und muss von Hand installiert werden.",
            _ => $"CelloManager wurde nicht mit „{platform.StartScriptName}“ gestartet und kann sich deshalb nicht selbst aktualisieren.",
        };
    }

    private async Task RequestLatest(DateTimeOffset now)
    {
        try
        {
            ReleaseInfo? latest = await source.GetLatest(CancellationToken.None).ConfigureAwait(false);
            ReleaseInfo? release = latest?.Version > appVersion ? latest : null;
            Change(status => ApplyRelease(status with { LastCheck = now, CheckError = null }, release));
        }
        catch (Exception exception)
        {
            // Information, because warnings are shown as a message in every browser.
            logger.LogInformation(new EventId(7001, "UpdateCheckFailed"), exception, "The latest release could not be read");
            Change(status => status with { LastCheck = now, CheckError = "GitHub ist nicht erreichbar oder begrenzt die Anfragen." });
        }
    }

    /// <summary>Called under the lock. A running installation keeps its release, so that its display stays correct.</summary>
    private UpdateStatus ApplyRelease(UpdateStatus status, ReleaseInfo? release)
    {
        if(_isInstalling) return status;

        _release = release;
        return status with
               {
                   Available = release is null ? null : new UpdateRelease(release.Version.ToString(3), release.Notes, release.PublishedAt, release.PageUrl.AbsoluteUri),
                   Obstacle = GetObstacle(installation, release),
               };
    }

    // The work only ends after a failure; otherwise it lasts until the restart.
    private async Task Run(ReleaseInfo release, IDisposable work)
    {
        try
        {
            await installer.Prepare(release, (step, progress) => Change(status => status with { Step = step, Progress = progress }), CancellationToken.None).ConfigureAwait(false);
            logger.LogInformation(new EventId(7002, "UpdatePrepared"), "Version {Version} is installed and waits for the restart", release.Version);
            Change(status => status with { Step = UpdateStep.Restarting, Progress = 0 });

            // Lets the browsers receive the last step.
            await Task.Delay(RestartDelay).ConfigureAwait(false);
            logger.LogInformation(new EventId(7003, "UpdateRestart"), "The server restarts for version {Version}", release.Version);
            restart.Restart();
        }
        catch (Exception exception)
        {
            work.Dispose();
            logger.LogError(new EventId(7004, "UpdateFailed"), exception, "Version {Version} could not be installed", release.Version);
            string message = exception is UpdateException ? exception.Message : "Das Update ist unerwartet fehlgeschlagen. Einzelheiten stehen in der neuesten Datei im Ordner „Log“.";
            Change(status =>
                   {
                       _isInstalling = false;
                       return status with { Step = UpdateStep.None, Progress = 0, InstallError = message };
                   });
        }
    }

    private void Change(Func<UpdateStatus, UpdateStatus> change)
    {
        lock (_lock)
        {
            _status.OnNext(change(_status.Value));
        }
    }
}
