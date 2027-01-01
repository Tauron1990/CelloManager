using CelloManager.Core.Data;
using ColloManager.Services.Logic.Feedback;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>Deletes the closed feedback whose retention time is over.</summary>
public sealed class FeedbackCleanUp(FeedbackRepository repository, FeedbackRetentionStore retentionStore, TimeProvider timeProvider, ILogger<FeedbackCleanUp> logger)
{
    public async Task Run()
    {
        if(await retentionStore.GetStored().ConfigureAwait(false) is not { } retention)
        {
            return;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();
        int count = await repository.Remove(entry => retention.IsExpired(entry, now)).ConfigureAwait(false);
        logger.LogInformation(new EventId(13008, "ExpiredFeedbackDeleted"), "{Count} expired feedback entries were deleted", count);
    }
}
