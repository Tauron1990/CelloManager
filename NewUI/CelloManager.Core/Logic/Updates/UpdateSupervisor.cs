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

    /// <summary>
    ///     Returns the exit code for the start script: <see cref="UpdateStartup.RestartExitCode" /> to start the active version,
    ///     otherwise the code of the new version or 1 if the way back failed.
    /// </summary>
    /// <param name="arguments">Arguments for the new version.</param>
    /// <param name="stopping">Cancelled when the user closes the window; the update then stays pending.</param>
    public Task<int> Run(IReadOnlyList<string> arguments, CancellationToken stopping) => throw new NotImplementedException();
}
