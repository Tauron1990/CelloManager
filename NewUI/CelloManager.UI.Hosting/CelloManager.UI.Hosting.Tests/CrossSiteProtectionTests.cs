// ReSharper disable All
using System.Net;
using System.Reflection;
using System.Text;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

public sealed class CrossSiteProtectionTests
{
    private const string PlaceOrder = "/api/order-manager/place-order";

    [Theory]
    [InlineData("localhost:5227", "http://localhost:5227", null)]
    [InlineData("192.168.1.5:5227", "http://192.168.1.5:5227", null)]
    [InlineData("[::1]:5227", "http://[::1]:5227", null)]
    [InlineData("localhost", "https://localhost", "same-origin")]
    [InlineData("localhost", null, null)]
    public async Task OwnOriginAndNonBrowserClients_MayWrite(string host, string? origin, string? fetchSite)
        => Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Post, PlaceOrder, host, origin, fetchSite));

    [Theory]
    [InlineData("https://evil.example", null)]
    [InlineData("https://evil.example", "cross-site")]
    [InlineData("http://localhost:3000", null)]
    [InlineData("http://localhost:3000", "same-site")]
    [InlineData("null", null)]
    [InlineData(null, "cross-site")]
    public async Task ForeignOrigin_MayNotWrite(string? origin, string? fetchSite)
    {
        foreach (string path in new[] { PlaceOrder, "/api/spool-manager/import", "/api/spool-manager/legacy-import", "/api/spool-manager/delete" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, await Send(HttpMethod.Post, path, "localhost:5227", origin, fetchSite));
        }
    }

    [Fact]
    public async Task ReboundHostName_IsRejectedAlthoughOriginMatches()
    {
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Post, PlaceOrder, "evil.example:5227", "http://evil.example:5227", "same-origin"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Get, "/api/order-manager/", "evil.example:5227", null, null));
    }

    [Fact]
    public async Task ConfiguredHostName_IsAccepted()
        => Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Post, PlaceOrder, "cello.example", "http://cello.example", null, "cello.example"));

    [Fact]
    public async Task ForeignLinkToTheApplication_StillWorks()
        => Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Get, "/client-route", "localhost:5227", null, "cross-site"));

    [Fact]
    public async Task Responses_ForbidForeignFrames()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        foreach (string path in new[] { "/client-route", "/index.html" })
        {
            using HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(["frame-ancestors 'self'"], response.Headers.GetValues("Content-Security-Policy"));
            Assert.Equal(["SAMEORIGIN"], response.Headers.GetValues("X-Frame-Options"));
        }
    }

    [Fact]
    public void TrustedHosts_AcceptMachineNameAndRejectInvalidEntries()
    {
        Assert.True(new TrustedHosts().IsTrusted(new HostString(Dns.GetHostName(), 5227)));
        Assert.False(new TrustedHosts().IsTrusted(new HostString($"{Dns.GetHostName()}.evil.example")));
        Assert.False(new TrustedHosts().IsTrusted(default));
        Assert.Throws<ArgumentException>(() => new TrustedHosts(["https://cello.example"]));
        Assert.Throws<ArgumentException>(() => new TrustedHosts(["*"]));
    }

    private static async Task<HttpStatusCode> Send(HttpMethod method, string path, string host, string? origin, string? fetchSite, string? trustedHost = null)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using WebApplicationFactory<Program> configured = factory.WithWebHostBuilder(builder =>
                                                                                           {
                                                                                               if(trustedHost is not null)
                                                                                               {
                                                                                                   builder.UseSetting("TrustedHosts:0", trustedHost);
                                                                                               }
                                                                                           });
        using HttpClient client = configured.CreateClient();
        using HttpRequestMessage request = new(method, path);
        if(method == HttpMethod.Post)
        {
            request.Content = new StringContent(string.Empty, Encoding.UTF8, "text/plain");
        }

        request.Headers.Host = host;
        AddHeader(request, "Origin", origin);
        AddHeader(request, "Sec-Fetch-Site", fetchSite);

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static void AddHeader(HttpRequestMessage request, string name, string? value)
    {
        if(value is not null)
        {
            request.Headers.Add(name, value);
        }
    }

    private static IsolatedHostFactory CreateFactory() => new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}