using CelloManager.Core.Data;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>Deletes the closed feedback whose retention time is over.</summary>
#pragma warning disable CS9113 // Used by the implementation.
public sealed class FeedbackCleanUp(FeedbackRepository repository, FeedbackRetentionStore retentionStore, TimeProvider timeProvider, ILogger<FeedbackCleanUp> logger)
#pragma warning restore CS9113
{
    public Task Run() => throw new NotImplementedException();
}
