using System.Net;
using ColloManager.Services.Logic.Https;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class HttpsManagerApi(IEventApi events, IHttpsManagerApi api) : IHttpsManager
{
    public IObservable<HttpsStatus> Status => events.HttpsStatus;

    public Task<HttpsResult> TurnOn(HttpsInput input) => Send(() => api.TurnOn(input));

    public Task<HttpsResult> TurnOff() => Send(api.TurnOff);

    public Task<HttpsResult> SetAllowHttp(bool isAllowed) => Send(() => api.SetAllowHttp(isAllowed));

    public Task<HttpsResult> CreateRootCertificate() => Send(api.CreateRootCertificate);

    private static async Task<HttpsResult> Send(Func<Task> change)
    {
        try
        {
            await change().ConfigureAwait(false);
            return HttpsResult.Done;
        }
        catch (ApiException e) when (e.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.UnprocessableEntity)
        {
            return await ReadResult(e).ConfigureAwait(false);
        }
    }

    private static async Task<HttpsResult> ReadResult(ApiException error)
    {
        try
        {
            if(await error.GetContentAsAsync<HttpsResult>().ConfigureAwait(false) is { Outcome: not HttpsOutcome.Done } result)
            {
                return result;
            }
        }
        catch (Exception)
        {
            // An unreadable response leaves only the message of the exception.
        }

        return HttpsResult.Rejected(error.Message);
    }
}
