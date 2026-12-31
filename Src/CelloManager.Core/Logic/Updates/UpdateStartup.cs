using ColloManager.Services.Logic.Updates;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Decides what a started program does and finishes the first start of a new version.</summary>
public static class UpdateStartup
{
    /// <summary>Exit code that lets the start script start the active version again.</summary>
    public const int RestartExitCode = 10;

    /// <param name="installation">The installation of the running program, or null outside of one.</param>
    /// <param name="state">The stored state, or null if there is none.</param>
    /// <param name="firstStart">Value of <see cref="Installation.FirstStartVariable" />.</param>
    public static StartMode Decide(Installation? installation, InstallationState? state, string? firstStart)
    {
        if(installation is null || state?.Pending is not { } pending) return StartMode.Normal;

        if(installation.StartScript > 0 && string.Equals(installation.Version, state.Active, StringComparison.Ordinal)) return StartMode.Supervise;

        return pending.Failure is null
            && string.Equals(installation.Version, pending.Version, StringComparison.Ordinal)
            && string.Equals(firstStart, pending.Version, StringComparison.Ordinal)
            ? StartMode.FirstStart
            : StartMode.Refuse;
    }

    /// <summary>Makes the running version the active one. From now on nothing is ever restored for this update.</summary>
    public static void Confirm(Installation installation, InstallationStateFile file, DateTimeOffset time)
    {
        InstallationState? state = file.Read();
        if(state?.Pending is not { Failure: null } pending || !string.Equals(pending.Version, installation.Version, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Version {installation.Version} is not waiting for its first start.");
        }

        file.Write(new InstallationState(installation.Version, state.Active, null, new UpdateResult(installation.Version, time)));
    }
}
