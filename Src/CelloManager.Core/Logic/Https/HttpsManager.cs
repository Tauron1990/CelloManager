using System.Runtime.CompilerServices;
using CelloManager.Core.Logic.Feedback;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Https;

/// <summary>Checks every change for the PC of the server. Scoped like the manager of the feedback, because the answer depends on the caller.</summary>
public sealed class HttpsManager(HttpsServer server, IFeedbackAccessSource accessSource, ILogger<HttpsManager> logger) : IHttpsManager
{
    public IObservable<HttpsStatus> Status => server.Status;

    public Task<HttpsResult> TurnOn(HttpsInput input) => Change(() => server.TurnOn(input));

    public Task<HttpsResult> TurnOff() => Change(server.TurnOff);

    public Task<HttpsResult> SetAllowHttp(bool isAllowed) => Change(() => server.SetAllowHttp(isAllowed));

    public Task<HttpsResult> CreateRootCertificate() => Change(server.CreateRootCertificate);

    private async Task<HttpsResult> Change(Func<HttpsResult> change, [CallerMemberName] string operation = "")
    {
        FeedbackAccess access = await accessSource.GetAccess().ConfigureAwait(false);
        if(access == FeedbackAccess.ServerPc)
        {
            // Works with files and keys, which would block the caller.
            return await Task.Run(change).ConfigureAwait(false);
        }

        logger.LogWarning(
            new EventId(15005, "HttpsChangeForbidden"),
            "A change of HTTPS ({Operation}) was rejected, because it did not come from the PC of the server ({Access})",
            operation,
            access);
        return HttpsResult.Forbidden;
    }
}
