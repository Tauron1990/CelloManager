// ReSharper disable All

using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Reactive.Linq;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using CelloManager.Core.Logic.Https;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>
///     The real host with HTTPS settings and disposable data. With the real web server it listens only on 127.0.0.1; the address
///     of the caller is that of <see cref="Connection" />, so that another computer can be simulated.
/// </summary>
internal sealed class HttpsHost : IAsyncDisposable
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(15);

    public static readonly IPAddress OtherComputer = IPAddress.Parse("192.168.1.11");

    private readonly bool _isReal;
    private readonly IsolatedHostFactory _isolated;
    private readonly WebApplicationFactory<Program> _factory;

    private HttpsHost(bool isReal, bool isContainer, string? pathBase, IReadOnlyDictionary<string, string> settings)
    {
        _isReal = isReal;
        _isolated = new IsolatedHostFactory(DispatchProxy.Create<ISpoolManager, EventSpoolManager>(), pathBase);
        _factory = _isolated.WithWebHostBuilder(builder =>
                                                {
                                                    if(isReal) builder.UseSetting("urls", $"http://127.0.0.1:{HttpPort}");
                                                    foreach ((string name, string value) in settings) builder.UseSetting(name, value);
                                                    builder.ConfigureTestServices(services =>
                                                                                  {
                                                                                      services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter>(Connection));
                                                                                      services.RemoveAll<ContainerEnvironment>();
                                                                                      services.AddSingleton(new ContainerEnvironment(isContainer));
                                                                                  });
                                                });
        if(isReal) _factory.UseKestrel();
    }

    public FakeConnectionFilter Connection { get; } = new();

    public int HttpPort { get; } = FindPort();

    public string DatabaseDirectory => _isolated.DatabaseDirectory;

    public IServiceProvider Services => _factory.Services;

    public HttpsServer Server => Services.GetRequiredService<HttpsServer>();

    /// <summary>Uses the real web server with real connections.</summary>
    public static HttpsHost StartReal(params (string Name, string Value)[] settings) => Start(new HttpsHost(true, false, null, settings.ToDictionary(item => item.Name, item => item.Value)));

    /// <summary>Uses the in-memory server, which knows no encryption: every request is an HTTP request.</summary>
    public static HttpsHost StartInMemory(bool isContainer = false, string? pathBase = null, params (string Name, string Value)[] settings)
        => Start(new HttpsHost(false, isContainer, pathBase, settings.ToDictionary(item => item.Name, item => item.Value)));

    public static int FindPort()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>A client without automatic redirects.</summary>
    public HttpClient CreateClient()
        => _isReal
            ? new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri($"http://127.0.0.1:{HttpPort}"), Timeout = Limit }
            : _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public WebSocketClient CreateWebSocketClient() => _factory.Server.CreateWebSocketClient();

    /// <summary>A client for the real web server that reports the received certificate and accepts every one.</summary>
    public static HttpClient CreateTrustingClient(int port, Action<X509Certificate2>? received = null)
    {
        SocketsHttpHandler handler = new()
                                     {
                                         AllowAutoRedirect = false,
                                         SslOptions = new SslClientAuthenticationOptions
                                                      {
                                                          RemoteCertificateValidationCallback = (_, certificate, _, _) =>
                                                                                                {
                                                                                                    received?.Invoke(X509CertificateLoader.LoadCertificate(certificate!.GetRawCertData()));
                                                                                                    return true;
                                                                                                },
                                                      },
                                     };
        return new HttpClient(handler) { BaseAddress = new Uri($"https://127.0.0.1:{port}"), Timeout = Limit };
    }

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _isolated.DisposeAsync();
    }

    private static HttpsHost Start(HttpsHost host)
    {
        _ = host.Services;
        return host;
    }

    /// <summary>Knows only the streams that the live events need.</summary>
    private class EventSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name switch
            {
                $"get_{nameof(ISpoolManager.CurrentSpools)}" => Observable.Never<IChangeSet<ReadySpoolModel, EntityId>>(),
                $"get_{nameof(ISpoolManager.KnowenCategorys)}" => Observable.Never<IChangeSet<SpoolCategory, SpoolCategory>>(),
                $"get_{nameof(ISpoolManager.Count)}" => Observable.Never<SpoolAmount>(),
                _ => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}"),
            };
    }
}
