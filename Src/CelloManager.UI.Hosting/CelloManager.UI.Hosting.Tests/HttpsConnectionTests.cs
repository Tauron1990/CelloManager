// ReSharper disable All

using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reactive.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>HTTPS with the real web server. The clients accept every certificate, like a user who passes the warning of the browser.</summary>
public sealed class HttpsConnectionTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TurnedOff_OnlyHttpIsOffered()
    {
        await using HttpsHost host = HttpsHost.StartReal();
        using HttpClient client = host.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/health", Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([$"http://127.0.0.1:{host.HttpPort}"], GetAddresses(host));
        Assert.False(Directory.Exists(Path.Combine(host.DatabaseDirectory, "Https")));
        Assert.Equal(HttpsState.Off, host.Server.CurrentStatus.State);
    }

    [Fact]
    public async Task TurnedOn_BothPortsAnswerWithoutRedirectAndWithoutInstructionsForTheBrowser()
    {
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"));
        List<X509Certificate2> certificates = [];
        using HttpClient http = host.CreateClient();
        using HttpClient https = HttpsHost.CreateTrustingClient(port, certificates.Add);

        foreach (HttpClient client in new[] { http, https })
        {
            using HttpResponseMessage response = await client.GetAsync("/", Token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("Strict-Transport-Security"));
            // HTTP/3 would use another port type that no firewall rule covers.
            Assert.False(response.Headers.Contains("Alt-Svc"));
            Assert.DoesNotContain(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies) ? cookies : [], cookie => cookie.Contains("secure", StringComparison.OrdinalIgnoreCase));
        }

        byte[] download = await http.GetByteArrayAsync("/api/https-manager/root-certificate", Token);
        Assert.DoesNotContain("PRIVATE", Encoding.ASCII.GetString(download), StringComparison.Ordinal);
        using X509Certificate2 root = X509CertificateLoader.LoadCertificate(download);
        Assert.Equal(host.Server.CurrentStatus.Certificate!.RootSha1, root.GetCertHashString());
        Assert.True(certificates[0].MatchesHostname("127.0.0.1", false, false));
        using X509Chain chain = new();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        Assert.True(chain.Build(certificates[0]));
    }

    [Theory]
    [InlineData("1.1", "https", null, true)]
    [InlineData("2.0", "https", null, true)]
    [InlineData("1.1", "https", "evil.example", false)]
    [InlineData("2.0", "https", "evil.example", false)]
    [InlineData("1.1", "http", null, false)]
    [InlineData("2.0", "http", null, false)]
    public async Task CircuitOpensOnlyForTheOwnEncryptedPage(string version, string scheme, string? foreignHost, bool isAllowed)
    {
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"));
        using ClientWebSocket socket = new();

        Task<string> opening = OpenCircuit(socket, port, Version.Parse(version), $"{scheme}://{foreignHost ?? $"127.0.0.1:{port}"}");

        if(isAllowed) Assert.Equal("{}\u001e", await opening);
        else
        {
            await Assert.ThrowsAsync<WebSocketException>(() => opening);
            Assert.Equal(HttpStatusCode.Forbidden, socket.HttpStatusCode);
        }
    }

    [Fact]
    public async Task OtherProtectionRulesApplyAsWithHttp()
    {
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"));
        using HttpClient client = HttpsHost.CreateTrustingClient(port);

        Assert.Equal(HttpStatusCode.Forbidden, await Send(HttpMethod.Post, null, "https://evil.example"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Get, "evil.example", null));
        Assert.Equal("\"ServerPc\"", await client.GetStringAsync("/api/feedback-manager/access", Token));
        host.Connection.Remote = HttpsHost.OtherComputer;
        Assert.Equal("\"ReadOnly\"", await client.GetStringAsync("/api/feedback-manager/access", Token));

        async Task<HttpStatusCode> Send(HttpMethod method, string? name, string? origin)
        {
            using HttpRequestMessage request = new(method, "/api/update-manager/check");
            request.Headers.Host = name;
            if(origin is not null) request.Headers.Add("Origin", origin);
            using HttpResponseMessage response = await client.SendAsync(request, Token);
            return response.StatusCode;
        }
    }

    [Theory]
    [InlineData("1.1")]
    [InlineData("2.0")]
    public async Task LiveEventsArriveOverHttps(string version)
    {
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"), ("Https:Password", "streng-geheim-4711"));
        using HttpClient client = HttpsHost.CreateTrustingClient(port);
        client.DefaultRequestVersion = Version.Parse(version);
        client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact;
        using Stream stream = await client.GetStreamAsync("/api/Events", Token);

        string data = await ReadEvent(stream, "HttpsStatus");

        Assert.Contains("\"Running\"", data, StringComparison.Ordinal);
        Assert.Contains("\"hasPassword\":true", data, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("streng-geheim", data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OccupiedPort_TheServerStartsWithHttpAndNamesTheReason()
    {
        using TcpListener other = new(IPAddress.Loopback, 0) { ExclusiveAddressUse = true };
        other.Start();
        int port = ((IPEndPoint)other.LocalEndpoint).Port;

        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"));

        await AssertFaulted(host, port);
    }

    [Fact]
    public async Task PortOfHttp_TheServerStartsWithHttpAndNamesTheReason()
    {
        int port = HttpsHost.FindPort();

        await using HttpsHost host = HttpsHost.StartReal(("urls", $"http://127.0.0.1:{port}"), ("Https:Enabled", "true"), ("Https:Port", $"{port}"));

        Assert.Equal(HttpsState.Faulted, host.Server.CurrentStatus.State);
        Assert.Contains($"{port}", host.Server.CurrentStatus.Problem, StringComparison.Ordinal);
        using HttpClient client = new() { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
        using HttpResponseMessage response = await client.GetAsync("/health", Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UnusableCertificate_TheServerStartsWithHttpAndRefusesHttps()
    {
        int port = HttpsHost.FindPort();
        string missing = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pfx");

        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"), ("Https:CertificateFile", missing));

        await AssertFaulted(host, missing);
        using HttpClient https = HttpsHost.CreateTrustingClient(port);
        await Assert.ThrowsAsync<HttpRequestException>(() => https.GetAsync("/health", Token));
    }

    [Fact]
    public async Task NewRootCertificate_AppliesToTheNextConnection()
    {
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"));
        List<X509Certificate2> certificates = [];

        await Connect();
        Assert.Equal(HttpsResult.Done, host.Server.CreateRootCertificate());
        await Connect();

        Assert.Equal(2, certificates.Count);
        Assert.NotEqual(certificates[0].RawData, certificates[1].RawData);
        Assert.Equal(host.Server.Certificate!.Certificate.RawData, certificates[1].RawData);

        async Task Connect()
        {
            using HttpClient client = HttpsHost.CreateTrustingClient(port, certificates.Add);
            using HttpResponseMessage response = await client.GetAsync("/health", Token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task ClosingHttp_EndsOpenConnectionsOfOtherComputersButNotHttps()
    {
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Https:Enabled", "true"), ("Https:Port", $"{port}"));
        host.Connection.Local = FakeConnectionFilter.Server;
        host.Connection.Remote = HttpsHost.OtherComputer;
        using HttpClient http = host.CreateClient();
        using HttpClient https = HttpsHost.CreateTrustingClient(port);
        using Stream httpEvents = await http.GetStreamAsync("/api/Events", Token);
        using Stream httpsEvents = await https.GetStreamAsync("/api/Events", Token);
        await ReadEvent(httpEvents, "HttpsStatus");
        using ClientWebSocket circuit = new();
        await circuit.ConnectAsync(new Uri($"ws://127.0.0.1:{host.HttpPort}/_blazor"), Token);
        host.Connection.Remote = host.Connection.Local = IPAddress.Loopback;
        using Stream ownEvents = await http.GetStreamAsync("/api/Events", Token);

        host.Server.Access.Change(false);

        await Assert.ThrowsAnyAsync<IOException>(() => ReadToEnd(httpEvents)).WaitAsync(HttpsHost.Limit, Token);
        await Assert.ThrowsAsync<WebSocketException>(() => circuit.ReceiveAsync(new byte[10], Token)).WaitAsync(HttpsHost.Limit, Token);
        host.Server.ReportPortProblem("Neuer Zustand");
        Assert.Contains("Neuer Zustand", await ReadEvent(httpsEvents, "HttpsStatus", "Neuer Zustand"), StringComparison.Ordinal);
        Assert.Contains("Neuer Zustand", await ReadEvent(ownEvents, "HttpsStatus", "Neuer Zustand"), StringComparison.Ordinal);
        host.Connection.Local = FakeConnectionFilter.Server;
        host.Connection.Remote = HttpsHost.OtherComputer;
        using HttpResponseMessage rejected = await http.GetAsync("/api/feedback-manager/access", Token);
        using HttpResponseMessage accepted = await https.GetAsync("/api/feedback-manager/access", Token);
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (rejected.StatusCode, accepted.StatusCode));

        host.Server.Access.Change(true);
        using HttpResponseMessage opened = await http.GetAsync("/api/feedback-manager/access", Token);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
    }

    [Theory]
    [InlineData("http://0.0.0.0:5000", "https://0.0.0.0:5001")]
    [InlineData("http://localhost:5227", "https://localhost:5001")]
    [InlineData("http://*:80", "https://*:5001")]
    [InlineData("http://+:80", "https://*:5001")]
    [InlineData("http://[::]:80", "https://*:5001")]
    [InlineData("http://buero-pc:80", "https://*:5001")]
    [InlineData("http://192.168.1.10:5000;http://localhost:5000", "https://192.168.1.10:5001;https://localhost:5001")]
    [InlineData("http://127.0.0.1:5000;http://localhost:5002", "https://localhost:5001")]
    [InlineData("http://localhost:5000;http://0.0.0.0:5002", "https://0.0.0.0:5001")]
    [InlineData("http://localhost:5000;http://*:5002;http://192.168.1.10:5003", "https://*:5001")]
    [InlineData(null, "https://localhost:5001")]
    public void HttpsIsReachableFromWhereHttpIs(string? urls, string expected)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(urls is null ? [] : [new("urls", urls)]).Build();

        Assert.Equal(expected.Split(';').Order(StringComparer.Ordinal), HttpsEndpoint.CreateUrls(configuration, 5001).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void OtherWaysToSetTheAddressesAreKnown()
    {
        IConfiguration ports = new ConfigurationBuilder().AddInMemoryCollection([new("HTTP_PORTS", "8080;8081")]).Build();
        IConfiguration endpoints = new ConfigurationBuilder().AddInMemoryCollection([new("urls", "http://*:5000"), new("Kestrel:Endpoints:Intranet:Url", "http://192.168.1.10:80")]).Build();

        Assert.Equal(["https://*:5001"], HttpsEndpoint.CreateUrls(ports, 5001));
        Assert.Equal([8080, 8081], HttpsEndpoint.GetPorts(ports).Order());
        Assert.Equal(["https://192.168.1.10:5001"], HttpsEndpoint.CreateUrls(endpoints, 5001));
        Assert.Equal([80], HttpsEndpoint.GetPorts(endpoints));
    }

    [Fact]
    public async Task AddressesFromTheKestrelSettingsStayInEffect()
    {
        int http = HttpsHost.FindPort();
        int port = HttpsHost.FindPort();
        await using HttpsHost host = HttpsHost.StartReal(("Kestrel:Endpoints:Intranet:Url", $"http://127.0.0.1:{http}"), ("Https:Enabled", "true"), ("Https:Port", $"{port}"));
        using HttpClient first = new() { BaseAddress = new Uri($"http://127.0.0.1:{http}") };
        using HttpClient second = HttpsHost.CreateTrustingClient(port);

        foreach (HttpClient client in new[] { first, second })
        {
            using HttpResponseMessage response = await client.GetAsync("/health", Token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Theory]
    [InlineData("Https:Enabled", "ja")]
    [InlineData("Https:Port", "0")]
    public async Task InvalidConfiguration_PreventsTheStart(string name, string value)
    {
        Exception exception = await Assert.ThrowsAnyAsync<Exception>(async () =>
                                                                     {
                                                                         await using HttpsHost host = HttpsHost.StartInMemory(settings: [(name, value)]);
                                                                     });

        Assert.Contains(name, exception.ToString(), StringComparison.Ordinal);
    }

    private static async Task AssertFaulted(HttpsHost host, object detail)
    {
        HttpsStatus status = host.Server.CurrentStatus;
        Assert.Equal(HttpsState.Faulted, status.State);
        Assert.Contains($"{detail}", status.Problem, StringComparison.Ordinal);
        using HttpClient client = host.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/health", Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await host.Services.GetRequiredService<IServerLogManager>()
                  .Entries.SelectMany(changes => changes)
                  .FirstAsync(change => change.Current.Severity == LogSeverity.Error && change.Current.Message.Contains(status.Problem!, StringComparison.Ordinal))
                  .Timeout(HttpsHost.Limit);
    }

    private static IEnumerable<string> GetAddresses(HttpsHost host)
        => host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;

    private static async Task<string> OpenCircuit(ClientWebSocket socket, int port, Version version, string origin)
    {
        socket.Options.HttpVersion = version;
        socket.Options.HttpVersionPolicy = HttpVersionPolicy.RequestVersionExact;
        socket.Options.CollectHttpResponseDetails = true;
        socket.Options.SetRequestHeader("Origin", origin);
        using SocketsHttpHandler handler = new() { SslOptions = { RemoteCertificateValidationCallback = (_, _, _, _) => true } };
        using HttpMessageInvoker invoker = new(handler);
        await socket.ConnectAsync(new Uri($"wss://127.0.0.1:{port}/_blazor"), invoker, Token);
        await socket.SendAsync(Encoding.UTF8.GetBytes("{\"protocol\":\"blazorpack\",\"version\":1}\u001e"), WebSocketMessageType.Text, true, Token);
        byte[] buffer = new byte[100];
        WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, Token).WaitAsync(HttpsHost.Limit, Token);
        return Encoding.UTF8.GetString(buffer, 0, result.Count);
    }

    /// <summary>Returns the data of the next event with this name and text.</summary>
    private static async Task<string> ReadEvent(Stream stream, string name, string text = "")
    {
        // For all events together: others arrive all the time, so a limit for each one would never end.
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
        limit.CancelAfter(HttpsHost.Limit);
        StreamReader reader = new(stream, leaveOpen: true);
        while (true)
        {
            string line = await reader.ReadLineAsync(limit.Token) ?? throw new EndOfStreamException();
            if(line != $"event: {name}") continue;

            string data = await reader.ReadLineAsync(limit.Token) ?? string.Empty;
            if(data.Contains(text, StringComparison.Ordinal)) return data;
        }
    }

    private static async Task ReadToEnd(Stream stream)
    {
        byte[] buffer = new byte[4096];
        while (await stream.ReadAsync(buffer, Token) > 0)
        {
        }
    }
}
