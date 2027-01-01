using System.Security.Cryptography.X509Certificates;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Knows the settings, the certificate and the problems of HTTPS. A problem never leaves this class as an exception, so
///     that the server runs on with HTTP. Passwords and keys never appear in a status, a log entry or a message.
/// </summary>
#pragma warning disable CS9113
public sealed class HttpsServer(HttpsStart start, HttpsEnvironment environment, IServerRestart restart, BackgroundWork backgroundWork, TimeProvider timeProvider, ILogger<HttpsServer> logger) : IDisposable
#pragma warning restore CS9113
{
    public HttpAccess Access => throw new NotImplementedException();

    /// <summary>The certificate for new connections; null while there is no usable one.</summary>
    public TlsCertificate? Certificate => throw new NotImplementedException();

    /// <summary>The root certificate without its private key; null for an own file.</summary>
    public X509Certificate2? RootCertificate => throw new NotImplementedException();

    public HttpsStatus CurrentStatus => throw new NotImplementedException();

    public IObservable<HttpsStatus> Status => throw new NotImplementedException();

    /// <summary>Loads the certificate and renews it if necessary. Called at the start and then at regular intervals.</summary>
    public void Check() => throw new NotImplementedException();

    /// <summary>Called by the web server if it cannot use the port.</summary>
    public void ReportPortProblem(string problem) => throw new NotImplementedException();

    public HttpsResult TurnOn(HttpsInput input) => throw new NotImplementedException();

    public HttpsResult TurnOff() => throw new NotImplementedException();

    public HttpsResult SetAllowHttp(bool isAllowed) => throw new NotImplementedException();

    public HttpsResult CreateRootCertificate() => throw new NotImplementedException();

    /// <summary>Returns the address for other computers. A requested name is kept if the certificate is valid for it.</summary>
    public string GetAddress(string? requestedHost = null) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
