using CelloManager.Core.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Deletes the completed jobs whose retention time is over.</summary>
#pragma warning disable CS9113 // Used by the implementation
public sealed class JobCleanUp(SpoolRepository repository, JobRetentionStore retentionStore, TimeProvider timeProvider, ILogger<JobCleanUp> logger)
#pragma warning restore CS9113
{
    public Task Run() => throw new NotImplementedException();
}
