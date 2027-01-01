using ColloManager.Services.Logic.Https;

namespace CelloManager.UI.Hosting.Client.Core;

#pragma warning disable CS9113
public sealed class HttpsManagerApi(IEventApi events, IHttpsManagerApi api) : IHttpsManager
#pragma warning restore CS9113
{
    public IObservable<HttpsStatus> Status => throw new NotImplementedException();

    public Task<HttpsResult> TurnOn(HttpsInput input) => throw new NotImplementedException();

    public Task<HttpsResult> TurnOff() => throw new NotImplementedException();

    public Task<HttpsResult> SetAllowHttp(bool isAllowed) => throw new NotImplementedException();

    public Task<HttpsResult> CreateRootCertificate() => throw new NotImplementedException();
}
