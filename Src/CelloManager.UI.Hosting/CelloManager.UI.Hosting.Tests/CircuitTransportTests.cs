// ReSharper disable All

using System.Net;
using System.Reflection;
using System.Text.Json;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>
///     The user of a circuit tells whether it belongs to the PC of the server. Long polling takes the user of every poll, and a
///     poll is a plain GET that any website can make the browser on that PC send. Only WebSockets, whose origin is checked,
///     may therefore open a circuit.
/// </summary>
public sealed class CircuitTransportTests
{
    [Fact]
    public async Task OnlyWebSocketsAreOffered()
    {
        await using IsolatedHostFactory factory = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());
        using HttpClient client = factory.CreateClient();

        using JsonDocument connection = await Negotiate(client);

        Assert.Equal(["WebSockets"], connection.RootElement.GetProperty("availableTransports").EnumerateArray().Select(transport => transport.GetProperty("transport").GetString()));
    }

    [Theory]
    [InlineData("GET", "/_blazor")]
    [InlineData("POST", "/_blazor/refresh")]
    public async Task PlainRequest_CannotReplaceTheUserOfAForeignCircuit(string method, string path)
    {
        // The attacker opens the connection, the PC of the server sends the request.
        FakeConnectionFilter connection = new() { Remote = IPAddress.Parse("192.168.1.11"), Local = FakeConnectionFilter.Server };
        await using IsolatedHostFactory isolated = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());
        await using WebApplicationFactory<Program> factory = connection.Apply(isolated);
        using HttpClient client = factory.CreateClient();
        using JsonDocument negotiated = await Negotiate(client);
        string token = Uri.EscapeDataString(negotiated.RootElement.GetProperty("connectionToken").GetString()!);

        connection.Remote = connection.Local = IPAddress.Loopback;
        using HttpRequestMessage request = new(new HttpMethod(method), $"{path}?id={token}");
        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.InRange((int)response.StatusCode, 400, 499);
    }

    private static async Task<JsonDocument> Negotiate(HttpClient client)
    {
        using HttpResponseMessage response = await client.PostAsync("/_blazor/negotiate?negotiateVersion=1", null, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}
