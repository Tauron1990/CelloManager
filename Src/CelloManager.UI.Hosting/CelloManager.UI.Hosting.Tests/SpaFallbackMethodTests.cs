// ReSharper disable All
using System.Net;
using System.Reflection;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

public sealed class SpaFallbackMethodTests
{
    [Theory]
    [InlineData("POST", "/client-route", null)]
    [InlineData("PUT", "/client-route", null)]
    [InlineData("PATCH", "/client-route", null)]
    [InlineData("DELETE", "/section/page", null)]
    [InlineData("POST", "/", null)]
    [InlineData("POST", "/index.html", null)]
    [InlineData("POST", "/mounted/client-route", "/mounted")]
    public async Task OtherMethods_AreNotAllowed(string method, string path, string? pathBase)
    {
        using HttpResponseMessage response = await Send(method, path, pathBase);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal(["GET", "HEAD"], response.Content.Headers.Allow.Order(StringComparer.Ordinal));
        Assert.Empty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("GET", "/client-route")]
    [InlineData("HEAD", "/client-route")]
    [InlineData("GET", "/")]
    public async Task GetAndHead_ReturnTheClientShell(string method, string path)
    {
        using HttpResponseMessage response = await Send(method, path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ClientShell_ReplacesMissingCryptoBeforeTheRuntimeStarts()
    {
        using HttpResponseMessage response = await Send("GET", "/client-route");
        string html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        int placeholder = html.IndexOf("Object.defineProperty(globalThis.crypto, 'subtle'", StringComparison.Ordinal);
        int runtime = html.IndexOf("_framework/blazor.webassembly.js", StringComparison.Ordinal);
        Assert.InRange(placeholder, 0, runtime);
    }

    [Theory]
    [InlineData("/api/not-a-route")]
    [InlineData("/api/spool-manager/not-a-route")]
    public async Task UnknownApiRoutes_StayNotFoundForWrites(string path)
    {
        using HttpResponseMessage response = await Send("POST", path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> Send(string method, string path, string? pathBase = null)
    {
        await using IsolatedHostFactory factory = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>(), pathBase);
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), path);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}