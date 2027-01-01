using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class FeedbackManagerApi(IEventApi events, IFeedbackManagerApi api) : IFeedbackManager
{
    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries => events.Feedback;

    public IObservable<FeedbackRetention> Retention => events.FeedbackRetention;

    public Task<FeedbackAccess> GetAccess() => api.GetAccess();

    public async Task<ErrorMessage?> Submit(FeedbackSubmission submission)
    {
        try
        {
            await api.Submit(submission).ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    public Task<FeedbackResult> Update(EntityId id, FeedbackState state, string? answer) => Send(() => api.Update(new FeedbackUpdateRequest(id, state, answer)));

    public Task<FeedbackResult> Delete(EntityId id) => Send(() => api.Delete(id));

    public Task<FeedbackResult> SaveRetention(FeedbackRetention retention) => Send(() => api.SaveRetention(retention));

    public Task<int> CountExpiring(FeedbackRetention retention) => api.CountExpiring(retention.Months);

    private static async Task<FeedbackResult> Send(Func<Task> change)
    {
        try
        {
            await change().ConfigureAwait(false);
            return FeedbackResult.Done;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return FeedbackResult.NotFound;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.Forbidden)
        {
            return FeedbackResult.Forbidden;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return FeedbackResult.Invalid((await ReadError(e).ConfigureAwait(false)).Message);
        }
    }

    private static async Task<ErrorMessage> ReadError(ApiException error)
    {
        try
        {
            if(await error.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) is { } message)
            {
                return message;
            }
        }
        catch (Exception)
        {
            // An unreadable response leaves only the message of the exception.
        }

        return new ErrorMessage("Rückmeldung", error.Message);
    }
}
