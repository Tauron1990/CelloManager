namespace CelloManager.Core.Logic.Updates;

/// <summary>Decides what a started program does and finishes the first start of a new version.</summary>
public static class UpdateStartup
{
    /// <summary>Exit code that lets the start script start the active version again.</summary>
    public const int RestartExitCode = 10;

    /// <param name="installation">The installation of the running program, or null outside of one.</param>
    /// <param name="state">The stored state, or null if there is none.</param>
    /// <param name="firstStart">Value of <see cref="Installation.FirstStartVariable" />.</param>
    public static StartMode Decide(Installation? installation, InstallationState? state, string? firstStart) => throw new NotImplementedException();

    /// <summary>Makes the running version the active one. From now on nothing is ever restored for this update.</summary>
    public static void Confirm(Installation installation, InstallationStateFile file, DateTimeOffset time) => throw new NotImplementedException();
}
