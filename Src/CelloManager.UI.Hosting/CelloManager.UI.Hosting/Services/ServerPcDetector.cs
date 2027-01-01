using System.Net;
using ColloManager.Services.Logic.Feedback;
using Microsoft.Net.Http.Headers;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Recognizes requests that come from the computer of the server itself. Only the addresses of the connection count.
///     Headers can only take the permission away, never grant it, because every client can send them.
/// </summary>
public static class ServerPcDetector
{
    private static readonly string[] ProxyHeaders = ["Forwarded", HeaderNames.Via, "X-Real-IP"];

    // X-Original-* is what remains after the framework has already applied X-Forwarded-* to the connection.
    private static readonly string[] ProxyHeaderPrefixes = ["X-Forwarded-", "X-Original-"];

    public static FeedbackAccess Detect(HttpContext context, ContainerEnvironment environment)
    {
        if(environment.IsContainer)
        {
            return FeedbackAccess.Container;
        }

        if(IsForwarded(context.Request))
        {
            return FeedbackAccess.Proxy;
        }

        return IsSameComputer(context.Connection.RemoteIpAddress, context.Connection.LocalIpAddress) ? FeedbackAccess.ServerPc : FeedbackAccess.ReadOnly;
    }

    // No browser uses HTTP/1.0, but nginx does by default, even if it sends no header of its own.
    private static bool IsForwarded(HttpRequest request)
        => HttpProtocol.IsHttp10(request.Protocol)
        || request.Headers.Keys.Any(name => ProxyHeaders.Contains(name, StringComparer.OrdinalIgnoreCase)
                                         || ProxyHeaderPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));

    // An unknown address proves nothing.
    private static bool IsSameComputer(IPAddress? remote, IPAddress? local)
    {
        if(remote is null || local is null)
        {
            return false;
        }

        IPAddress normalized = Normalize(remote);
        return IPAddress.IsLoopback(normalized) || normalized.GetAddressBytes().AsSpan().SequenceEqual(Normalize(local).GetAddressBytes());
    }

    private static IPAddress Normalize(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
