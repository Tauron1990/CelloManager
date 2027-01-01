using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;

namespace CelloManager.UI.Hosting.Client.Core;

#pragma warning disable CS9113 // Used by the implementation.
public sealed class FeedbackManagerApi(IEventApi events, IFeedbackManagerApi api) : IFeedbackManager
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
