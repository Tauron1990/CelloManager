using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Databases;

public interface IDatabaseCareManager
{
    /// <summary>The current state, delivered at once to every subscriber.</summary>
    IObservable<DatabaseCareStatus> Status { get; }

    /// <summary>Measures all databases again. The result arrives through <see cref="Status" />, also if they cannot be measured.</summary>
    Task Measure();

    /// <summary>
    ///     Starts to compact all databases and returns before it is finished. Returns the reason if it cannot start; null means
    ///     that it is running. The result arrives as <see cref="DatabaseCareStatus.LastCompaction" /> with the same id.
    /// </summary>
    /// <param name="runId">Created by the caller, so that it recognizes its result even if the response is lost.</param>
    Task<ErrorMessage?> Compact(EntityId runId);
}
