using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Updates;

public interface IUpdateManager
{
    /// <summary>The current state, delivered at once to every subscriber.</summary>
    IObservable<UpdateStatus> Status { get; }

    /// <summary>Asks for the latest release, at most once per minute. The result arrives through <see cref="Status" />.</summary>
    Task Check();

    /// <summary>
    ///     Starts the installation of the available release and returns before it is finished. Returns the reason if nothing can
    ///     be installed; null means that an installation is running, even if somebody else started it.
    /// </summary>
    Task<ErrorMessage?> Install();
}
