using System.Net;
using System.Net.Sockets;
using CelloManager.Core.Logic.Https;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.Options;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Opens only the port for HTTPS. If that fails, the web server would not start at all; this class reports the reason
///     instead and returns a listener that never receives a connection.
/// </summary>
internal sealed class HttpsListenerFactory(HttpsServer server, IOptions<SocketTransportOptions> options, ILoggerFactory loggerFactory) : IConnectionListenerFactory, IConnectionListenerFactorySelector
{
    private readonly SocketTransportFactory _sockets = new(options, loggerFactory);

    public bool CanBind(EndPoint endpoint) => endpoint is IPEndPoint { Port: var port } && port == server.Port;

    public async ValueTask<IConnectionListener> BindAsync(EndPoint endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _sockets.BindAsync(endpoint, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is AddressInUseException or SocketException { SocketErrorCode: SocketError.AccessDenied } || !HasFallback(endpoint))
        {
            server.ReportPortProblem(
                exception is AddressInUseException
                    ? $"Der Port {server.Port} wird bereits von einem anderen Programm verwendet."
                    : $"Der Port {server.Port} lässt sich nicht verwenden. Bitte einen anderen wählen.");
            return new ClosedListener(endpoint);
        }
    }

    // Without IPv6 the web server tries IPv4 next, but only if it receives the exception.
    private static bool HasFallback(EndPoint endpoint)
        => endpoint is IPEndPoint { Address: var address } && (address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.IPv6Loopback));

    private sealed class ClosedListener(EndPoint endpoint) : IConnectionListener
    {
        private readonly TaskCompletionSource<ConnectionContext?> _end = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public EndPoint EndPoint => endpoint;

        public ValueTask<ConnectionContext?> AcceptAsync(CancellationToken cancellationToken = default) => new(_end.Task.WaitAsync(cancellationToken));

        public ValueTask UnbindAsync(CancellationToken cancellationToken = default) => DisposeAsync();

        public ValueTask DisposeAsync()
        {
            _end.TrySetResult(null);
            return ValueTask.CompletedTask;
        }
    }
}
