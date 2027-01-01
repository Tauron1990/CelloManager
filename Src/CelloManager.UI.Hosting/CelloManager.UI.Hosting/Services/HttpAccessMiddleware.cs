using CelloManager.Core.Logic.Feedback;
using CelloManager.Core.Logic.Https;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using Microsoft.AspNetCore.Connections.Features;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Rejects other computers that use HTTP after it was closed for them, and ends their open connections. They only receive
///     a page with the new address, the root certificate and the state of the server.
/// </summary>
public sealed class HttpAccessMiddleware(RequestDelegate next, HttpsServer server)
{
    private const string Explanation = "CelloManager ist nur noch über HTTPS erreichbar.";

    private static readonly PathString RootCertificate = new($"/{HttpsGuide.RootCertificatePath}");

    public async Task InvokeAsync(HttpContext context)
    {
        // The connection decides, because every client can send a header that claims encryption.
        if(context.Features.Get<ITlsHandshakeFeature>() is not null || IsAlwaysAllowed(context.Request) || await IsServerPc(context).ConfigureAwait(false))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        if(server.Access.Current is not { } open)
        {
            await Reject(context).ConfigureAwait(false);
            return;
        }

        // Also ends event streams and circuits that were opened before.
        using CancellationTokenRegistration closed = open.Register(context.Abort);
        await next(context).ConfigureAwait(false);
    }

    private static bool IsAlwaysAllowed(HttpRequest request) => IsReading(request) && (IsPath(request, "/health") || IsPath(request, RootCertificate));

    private static bool IsReading(HttpRequest request) => HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);

    private static bool IsPath(HttpRequest request, PathString path) => request.Path.Equals(path, StringComparison.OrdinalIgnoreCase);

    private static async Task<bool> IsServerPc(HttpContext context)
        => await context.RequestServices.GetRequiredService<IFeedbackAccessSource>().GetAccess().ConfigureAwait(false) == FeedbackAccess.ServerPc;

    private Task Reject(HttpContext context)
    {
        bool isPage = IsReading(context.Request) && context.Request.Headers.Accept.Any(types => types?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = isPage ? "text/html; charset=utf-8" : "text/plain; charset=utf-8";
        if(HttpMethods.IsHead(context.Request.Method)) return Task.CompletedTask;

        return context.Response.WriteAsync(isPage ? HttpsNoticePage.Create(server, context.Request) : Explanation, context.RequestAborted);
    }
}
