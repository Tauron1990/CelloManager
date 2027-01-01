using CelloManager.Core.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Https;

/// <summary>Checks every change for the PC of the server. Scoped like the manager of the feedback, because the answer depends on the caller.</summary>
#pragma warning disable CS9113
public sealed class HttpsManager(HttpsServer server, IFeedbackAccessSource accessSource, ILogger<HttpsManager> logger) : IHttpsManager
#pragma warning restore CS9113
{
    public IObservable<HttpsStatus> Status => throw new NotImplementedException();

    public Task<HttpsResult> TurnOn(HttpsInput input) => throw new NotImplementedException();

    public Task<HttpsResult> TurnOff() => throw new NotImplementedException();

    public Task<HttpsResult> SetAllowHttp(bool isAllowed) => throw new NotImplementedException();

    public Task<HttpsResult> CreateRootCertificate() => throw new NotImplementedException();
}
