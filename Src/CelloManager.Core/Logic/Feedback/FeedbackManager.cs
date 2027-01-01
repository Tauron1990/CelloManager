using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Feedback;

/// <summary>
///     Checks every change for the PC of the server. Unlike the other managers it is scoped, because the answer depends on
///     the caller: the request or the circuit. Texts, names and answers are never logged.
/// </summary>
#pragma warning disable CS9113 // Used by the implementation.
public sealed class FeedbackManager(
    FeedbackRepository repository,
    FeedbackRetentionStore retentionStore,
    IFeedbackAccessSource accessSource,
    TimeProvider timeProvider,
    ILogger<FeedbackManager> logger) : IFeedbackManager
#pragma warning restore CS9113
{
    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries => throw new NotImplementedException();

    public IObservable<FeedbackRetention> Retention => throw new NotImplementedException();

    public Task<FeedbackAccess> GetAccess() => throw new NotImplementedException();

    public Task<ErrorMessage?> Submit(FeedbackSubmission submission) => throw new NotImplementedException();

    public Task<FeedbackResult> Update(EntityId id, FeedbackState state, string? answer) => throw new NotImplementedException();

    public Task<FeedbackResult> Delete(EntityId id) => throw new NotImplementedException();

    public Task<FeedbackResult> SaveRetention(FeedbackRetention retention) => throw new NotImplementedException();

    public Task<int> CountExpiring(FeedbackRetention retention) => throw new NotImplementedException();
}
