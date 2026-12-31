using System.Diagnostics;
using ColloManager.Services.Logic.Updates;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Runs in the previous version: saves the databases, starts the new version and returns to the old state if it fails.</summary>
/// <param name="file">State of the installation.</param>
/// <param name="backup">Backup of the used databases.</param>
/// <param name="launcher">Starts the new version.</param>
/// <param name="report">Receives messages for the start window.</param>
/// <param name="startLimit">Time within which the new version must be ready.</param>
public sealed class UpdateSupervisor(InstallationStateFile file, DatabaseBackup backup, IVersionLauncher launcher, Action<string> report, TimeSpan startLimit)
{
    public static readonly TimeSpan StartLimit = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan ClosingTime = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     Returns the exit code for the start script: <see cref="UpdateStartup.RestartExitCode" /> to start the active version,
    ///     otherwise the code of the new version or 1 if the way back failed.
    /// </summary>
    /// <param name="arguments">Arguments for the new version.</param>
    /// <param name="stopping">Cancelled when the user closes the window; the update then stays pending.</param>
    public async Task<int> Run(IReadOnlyList<string> arguments, CancellationToken stopping)
    {
        if(file.Read()?.Pending is not { } update) return UpdateStartup.RestartExitCode;

        int exitCode = 0;
        string? failure = update.Failure ?? CreateBackup(update);
        if(failure is null)
        {
            (exitCode, failure) = await StartAndWatch(update, arguments, stopping).ConfigureAwait(false);
        }

        return failure is null ? exitCode : ReturnToPreviousVersion(update, failure);
    }

    private string? CreateBackup(PendingUpdate update)
    {
        try
        {
            backup.Create(update);
            return null;
        }
        catch (Exception exception)
        {
            return $"Die Datenbanken konnten nicht gesichert werden: {exception.Message}";
        }
    }

    private async Task<(int ExitCode, string? Failure)> StartAndWatch(PendingUpdate update, IReadOnlyList<string> arguments, CancellationToken stopping)
    {
        // A version started now would not receive the signal that already arrived.
        if(stopping.IsCancellationRequested) return (0, null);

        IVersionProcess process;
        try
        {
            process = launcher.Start(update.Version, arguments);
        }
        catch (Exception exception)
        {
            return (0, $"Die neue Version konnte nicht gestartet werden: {exception.Message}");
        }

        // Passes on a stop, even one that arrived while the version was started.
        using (process)
        using (stopping.Register(process.Stop))
        {
            return await Watch(process, update, stopping).ConfigureAwait(false);
        }
    }

    private async Task<(int ExitCode, string? Failure)> Watch(IVersionProcess process, PendingUpdate update, CancellationToken stopping)
    {
        if(!await WaitForResult(process, update, stopping).ConfigureAwait(false))
        {
            process.Kill();
            await process.Exit.ConfigureAwait(false);

            // The version may have become ready while it was being ended; then it already accepted data.
            return IsConfirmed(update)
                ? (UpdateStartup.RestartExitCode, null)
                : (0, "Die neue Version wurde nicht rechtzeitig bereit.");
        }

        // Remembered, because an installation by hand may replace the file while the confirmed version runs.
        bool wasConfirmed = IsConfirmed(update);
        int exitCode = await process.Exit.ConfigureAwait(false);
        if(wasConfirmed || IsConfirmed(update)) return (exitCode, null);

        // Closing the window ends the new version first; its end is no failure then.
        await Task.Delay(ClosingTime, CancellationToken.None).ConfigureAwait(false);
        return stopping.IsCancellationRequested ? (0, null) : (0, $"Die neue Version hat sich beim ersten Start beendet (Code {exitCode}).");
    }

    /// <summary>Returns false if the version neither became ready nor ended in time.</summary>
    private async Task<bool> WaitForResult(IVersionProcess process, PendingUpdate update, CancellationToken stopping)
    {
        long start = Stopwatch.GetTimestamp();
        while (!process.Exit.IsCompleted && !stopping.IsCancellationRequested && !IsConfirmed(update))
        {
            if(Stopwatch.GetElapsedTime(start) >= startLimit) return false;

            await Task.WhenAny(process.Exit, Task.Delay(PollInterval, CancellationToken.None)).ConfigureAwait(false);
        }

        return true;
    }

    private bool IsConfirmed(PendingUpdate update) => string.Equals(file.Read()?.Active, update.Version, StringComparison.Ordinal);

    private int ReturnToPreviousVersion(PendingUpdate update, string failure)
    {
        string directory = backup.GetDirectory(update);
        string hint = Directory.Exists(directory) ? $" Sicherung: {directory}" : string.Empty;
        try
        {
            // Stored first, so that a power failure during the way back continues it instead of starting the version again.
            InstallationState state = file.Read() ?? throw new InvalidOperationException("The state of the installation is missing.");
            file.Write(state with { Pending = update with { Failure = failure } });
            backup.Restore(update);
            file.Write(state with { Pending = null, LastUpdate = new UpdateResult(update.Version, DateTimeOffset.UtcNow, failure) });
            report($"Das Update auf Version {update.Version} ist fehlgeschlagen. {failure} Version {state.Active} wird mit den Daten von vor dem Update gestartet.{hint}");
            return UpdateStartup.RestartExitCode;
        }
        catch (Exception exception)
        {
            report($"FEHLER: Das Update auf Version {update.Version} ist fehlgeschlagen, und der alte Stand konnte nicht wiederhergestellt werden: {exception.Message}{hint}");
            return 1;
        }
    }
}
