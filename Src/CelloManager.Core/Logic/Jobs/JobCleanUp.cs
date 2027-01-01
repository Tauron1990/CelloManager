using CelloManager.Core.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Jobs;

/// <summary>Deletes the completed jobs whose retention time is over.</summary>
public sealed class JobCleanUp(SpoolRepository repository, JobRetentionStore retentionStore, TimeProvider timeProvider, ILogger<JobCleanUp> logger)
{
    public async Task Run()
    {
        if(await retentionStore.GetStored().ConfigureAwait(false) is not { } retention)
        {
            return;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        int count = await repository.Jobs.RemoveCompleted(completed => retention.IsExpired(completed, now)).ConfigureAwait(false);
        logger.LogInformation(new EventId(16007, "ExpiredJobsDeleted"), "{Count} expired jobs were deleted", count);
    }
}
