using Microsoft.AspNetCore.Antiforgery;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Keeps foreign websites from using the application through the user's browser. It needs neither HTTPS nor
///     authentication and does not restrict clients other than browsers.
/// </summary>
public sealed class CrossSiteProtectionMiddleware(
    RequestDelegate next,
    TrustedHosts trustedHosts,
    ICsrfProtection csrfProtection,
    ILogger<CrossSiteProtectionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Embedded in a foreign page, clicks would be sent as same-origin requests.
        context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'self'";
        context.Response.Headers.XFrameOptions = "SAMEORIGIN";

        if(!trustedHosts.IsTrusted(context.Request.Host))
        {
            logger.LogWarning(new EventId(4000, "UntrustedHostRejected"), "Request rejected because the host {Host} is not trusted; add it to TrustedHosts if it belongs to this server", context.Request.Host.Value);
            await Reject(context, StatusCodes.Status400BadRequest, "This host name is not listed in the TrustedHosts setting.").ConfigureAwait(false);
            return;
        }

        // The framework's own middleware only covers endpoints with antiforgery metadata, which the API does not have.
        CsrfProtectionResult result = await csrfProtection.ValidateAsync(context).ConfigureAwait(false);
        if(!result.IsAllowed || IsForeignWebSocket(context.Request))
        {
            logger.LogWarning(new EventId(4001, "CrossOriginRequestRejected"), "Cross-origin {Method} request from {Origin} rejected", context.Request.Method, context.Request.Headers.Origin.ToString());
            await Reject(context, StatusCodes.Status403Forbidden, "Cross-origin requests are not allowed.").ConfigureAwait(false);
            return;
        }

        await next(context).ConfigureAwait(false);
    }

    // A WebSocket starts with a GET request, which the check above always allows, and browsers let every website open one.
    private static bool IsForeignWebSocket(HttpRequest request)
        => request.Headers.Upgrade.Contains("websocket", StringComparer.OrdinalIgnoreCase)
        && request.Headers.Origin is [{ } origin, ..]
        && !(Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) && string.Equals(uri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase) && HasAllowedScheme(uri, request));

    // An unencrypted page is foreign to an encrypted connection. The other direction is allowed, because a proxy may add the encryption.
    private static bool HasAllowedScheme(Uri origin, HttpRequest request) => !request.IsHttps || string.Equals(origin.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal);

    private static Task Reject(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsync(message, context.RequestAborted);
    }
}