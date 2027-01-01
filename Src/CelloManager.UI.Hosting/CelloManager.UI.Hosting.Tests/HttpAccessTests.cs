// ReSharper disable All

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>What other computers still receive over HTTP after it was closed for them.</summary>
public sealed class HttpAccessTests
{
    private const string RootCertificate = "/api/https-manager/root-certificate";

    private static readonly (string, string)[] Closed = [("Https:Enabled", "true"), ("Https:AllowHttp", "false")];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/order-manager/")]
    [InlineData("GET", "/api/Events")]
    [InlineData("POST", "/api/order-manager/place-order")]
    [InlineData("PUT", "/api/https-manager/turn-off")]
    [InlineData("POST", RootCertificate)]
    [InlineData("GET", RootCertificate + "/x")]
    [InlineData("POST", "/_blazor/negotiate?negotiateVersion=1")]
    [InlineData("GET", "/_framework/blazor.web.js")]
    [InlineData("GET", "/index.html")]
    [InlineData("GET", "/healthy")]
    [InlineData("DELETE", "/health")]
    public async Task EverythingElseIsRejected(string method, string path)
    {
        await using HttpsHost host = StartForOtherComputer();

        using HttpResponseMessage response = await Send(host, method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("HTTPS", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData(RootCertificate)]
    public async Task HealthAndRootCertificateStayAvailable(string path)
    {
        await using HttpsHost host = StartForOtherComputer();

        using HttpResponseMessage response = await Send(host, "GET", path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RootCertificateIsAFileForWindows()
    {
        await using HttpsHost host = StartForOtherComputer();

        using HttpResponseMessage response = await Send(host, "GET", RootCertificate);

        Assert.Equal("application/x-x509-ca-cert", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(("attachment", HttpsGuide.RootCertificateName), (response.Content.Headers.ContentDisposition?.DispositionType, response.Content.Headers.ContentDisposition?.FileName?.Trim('"')));
        string text = await response.Content.ReadAsStringAsync(Token);
        Assert.StartsWith("-----BEGIN CERTIFICATE-----", text, StringComparison.Ordinal);
        Assert.DoesNotContain("PRIVATE", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/", "localhost", null)]
    [InlineData("/Orders", "10.255.255.1", null)]
    [InlineData("/options/update", "cello.example:5000", "cello.example")]
    public async Task BrowserReceivesThePageWithTheNewAddress(string path, string requestedHost, string? expectedHost)
    {
        await using HttpsHost host = StartForOtherComputer(("TrustedHosts:0", "cello.example"), ("Https:Port", "5443"));

        using HttpResponseMessage response = await Send(host, "GET", path, requestedHost, "text/html,application/xhtml+xml,*/*;q=0.8");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        string page = await response.Content.ReadAsStringAsync(Token);
        string address = $"https://{expectedHost ?? Environment.MachineName}:5443";
        Assert.Contains($"href=\"{address}\"", page, StringComparison.Ordinal);
        Assert.Contains($"href=\"{RootCertificate}\"", page, StringComparison.Ordinal);
        Assert.Contains(HttpsGuide.FormatFingerprint(host.Server.CurrentStatus.Certificate!.RootSha1!), page, StringComparison.Ordinal);
        Assert.Contains(HttpsGuide.FormatFingerprint(host.Server.CurrentStatus.Certificate!.RootSha256!), page, StringComparison.Ordinal);
        Assert.All(HttpsGuide.Steps, step => Assert.Contains(step, WebUtility.HtmlDecode(page), StringComparison.Ordinal));
        Assert.DoesNotContain("gestört", page, StringComparison.Ordinal);
        // The page needs nothing that would be rejected.
        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("src=", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PageWorksBelowAPathBase()
    {
        await using HttpsHost host = HttpsHost.StartInMemory(pathBase: "/cello", settings: Closed);
        UseOtherComputer(host);

        using HttpResponseMessage page = await Send(host, "GET", "/cello/", accept: "text/html");
        using HttpResponseMessage certificate = await Send(host, "GET", "/cello" + RootCertificate);
        using HttpResponseMessage health = await Send(host, "GET", "/cello/health");

        Assert.Contains($"href=\"/cello{RootCertificate}\"", await page.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (certificate.StatusCode, health.StatusCode));
    }

    [Fact]
    public async Task UnknownHostNameIsRejectedBefore()
    {
        await using HttpsHost host = StartForOtherComputer();

        using HttpResponseMessage response = await Send(host, "GET", "/", "evil.example", "text/html");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FaultIsNamedAndHttpStaysClosed()
    {
        await using HttpsHost host = StartForOtherComputer();
        host.Server.ReportPortProblem("Der Port ist <belegt>.");

        using HttpResponseMessage page = await Send(host, "GET", "/", accept: "text/html");
        using HttpResponseMessage data = await Send(host, "GET", "/api/order-manager/");

        string text = await page.Content.ReadAsStringAsync(Token);
        Assert.Contains("gestört", text, StringComparison.Ordinal);
        Assert.Contains("Server-PC", text, StringComparison.Ordinal);
        Assert.DoesNotContain("<belegt>", text, StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (page.StatusCode, data.StatusCode));
    }

    [Fact]
    public async Task OwnFileHasNoRootCertificateToInstall()
    {
        await using HttpsHost host = StartForOtherComputer(("Https:CertificateFile", Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pfx")));

        using HttpResponseMessage page = await Send(host, "GET", "/", accept: "text/html");
        using HttpResponseMessage certificate = await Send(host, "GET", RootCertificate);

        string text = await page.Content.ReadAsStringAsync(Token);
        Assert.Contains("gestört", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Stammzertifikat", text, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, certificate.StatusCode);
    }

    [Theory]
    [InlineData(null, false, HttpStatusCode.OK)]
    [InlineData("X-Forwarded-For", false, HttpStatusCode.Forbidden)]
    [InlineData("X-Forwarded-Proto", false, HttpStatusCode.Forbidden)]
    [InlineData("Via", false, HttpStatusCode.Forbidden)]
    [InlineData(null, true, HttpStatusCode.Forbidden)]
    public async Task OnlyTheServerPcItselfIsExcepted(string? header, bool isContainer, HttpStatusCode expected)
    {
        await using HttpsHost host = HttpsHost.StartInMemory(isContainer, settings: Closed);

        using HttpResponseMessage response = await Send(host, "GET", "/api/feedback-manager/access", header: header);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task CircuitOfAnotherComputerIsRejected()
    {
        await using HttpsHost host = StartForOtherComputer();

        await Assert.ThrowsAnyAsync<Exception>(() => host.CreateWebSocketClient().ConnectAsync(new Uri("ws://localhost/_blazor"), Token));
        host.Connection.Remote = host.Connection.Local = IPAddress.Loopback;
        using WebSocket socket = await host.CreateWebSocketClient().ConnectAsync(new Uri("ws://localhost/_blazor"), Token);
        Assert.Equal(WebSocketState.Open, socket.State);
    }

    [Theory]
    [InlineData("Https:Enabled", "false")]
    [InlineData("Https:Enabled", "true")]
    public async Task WithoutClosingOtherComputersUseHttpAsBefore(string name, string value)
    {
        // Without HTTPS the setting for HTTP has no effect.
        await using HttpsHost host = HttpsHost.StartInMemory(settings: value == "true" ? [(name, value)] : [(name, value), ("Https:AllowHttp", "false")]);
        UseOtherComputer(host);

        using HttpResponseMessage data = await Send(host, "GET", "/api/feedback-manager/access");
        using HttpResponseMessage page = await Send(host, "GET", "/Orders", accept: "text/html");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (data.StatusCode, page.StatusCode));
        Assert.DoesNotContain("nur noch verschlüsselt", await page.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
    }

    private static HttpsHost StartForOtherComputer(params (string, string)[] settings)
    {
        HttpsHost host = HttpsHost.StartInMemory(settings: [.. Closed, .. settings]);
        UseOtherComputer(host);
        return host;
    }

    private static void UseOtherComputer(HttpsHost host)
    {
        host.Connection.Local = FakeConnectionFilter.Server;
        host.Connection.Remote = HttpsHost.OtherComputer;
    }

    private static async Task<HttpResponseMessage> Send(HttpsHost host, string method, string path, string? name = null, string accept = "*/*", string? header = null)
    {
        using HttpClient client = host.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), path);
        request.Headers.Accept.ParseAdd(accept);
        if(name is not null) request.Headers.Host = name;
        if(header is not null) request.Headers.Add(header, header == "X-Forwarded-Proto" ? "https" : "1.1 proxy");
        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Token);
    }
}
