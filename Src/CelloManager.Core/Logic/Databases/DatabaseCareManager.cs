using CelloManager.Core.Data;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Databases;

#pragma warning disable CS9113
/// <param name="databases">All databases of the server.</param>
/// <param name="backgroundWork">Keeps the compaction apart from other background work.</param>
/// <param name="space">Measures the file system of a folder.</param>
/// <param name="logger">Logger.</param>
public sealed class DatabaseCareManager(
    IEnumerable<ServerDatabase> databases,
    BackgroundWork backgroundWork,
    Func<string, FolderSpace> space,
    ILogger<DatabaseCareManager> logger) : IDatabaseCareManager
#pragma warning restore CS9113
{
    public IObservable<DatabaseCareStatus> Status => throw new NotImplementedException();

    public Task Measure() => throw new NotImplementedException();

    public Task<ErrorMessage?> Compact(EntityId runId) => throw new NotImplementedException();

    /// <summary>Updates the statistics of all databases and compacts those with much empty space. Problems are only logged.</summary>
    public Task RunNightly() => throw new NotImplementedException();
}
