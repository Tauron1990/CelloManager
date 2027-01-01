// ReSharper disable All

using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using CelloManager.Core.Data;
using CelloManager.UI.Hosting.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>
///     On the first visit the user interface calls the manager on the server directly, without any endpoint. These tests open a
///     real circuit over a real connection and use the manager that the user interface would receive.
/// </summary>
public sealed class FeedbackCircuitTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(15);

    [Theory]
    [InlineData("localhost", null, false, FeedbackAccess.ServerPc)]
    [InlineData("127.0.0.1", null, false, FeedbackAccess.ServerPc)]
    [InlineData("localhost", "X-Forwarded-For", false, FeedbackAccess.Proxy)]
    [InlineData("localhost", "Forwarded", false, FeedbackAccess.Proxy)]
    [InlineData("localhost", "Via", false, FeedbackAccess.Proxy)]
    [InlineData("localhost", null, true, FeedbackAccess.Container)]
    public async Task ConnectionOfTheCircuitDecides(string host, string? header, bool isContainer, FeedbackAccess expected)
    {
        CircuitProbe probe = new();
        await using IsolatedHostFactory isolated = new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());
        await using WebApplicationFactory<Program> factory = isolated.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => Replace(services, probe, isContainer)));
        factory.UseKestrel(0);
        using HttpClient client = factory.CreateClient();
        FeedbackRepository repository = factory.Services.GetRequiredService<FeedbackRepository>();
        FeedbackEntry entry = new(EntityId.CreateNew(), FeedbackKind.Problem, "Text", null, DateTimeOffset.UtcNow, new FeedbackContext("1", "x", "/", "y", []), FeedbackState.New, null, null);
        await repository.Add(entry);

        using ClientWebSocket socket = await OpenCircuit(client.BaseAddress!, host, header);
        IFeedbackManager manager = await probe.Manager.Task.WaitAsync(Limit, TestContext.Current.CancellationToken);

        bool isAllowed = expected == FeedbackAccess.ServerPc;
        FeedbackResult result = isAllowed ? FeedbackResult.Done : FeedbackResult.Forbidden;
        Assert.Equal(expected, await manager.GetAccess());
        Assert.Equal(result, await manager.Update(entry.Id, FeedbackState.Done, null));
        Assert.Equal(result, await manager.SaveRetention(new FeedbackRetention(7)));
        Assert.Equal(isAllowed ? FeedbackState.Done : FeedbackState.New, Assert.Single(repository.GetAll()).State);
        Assert.Equal(result, await manager.Delete(entry.Id));
        Assert.Equal(isAllowed, repository.GetAll().Count == 0);
    }

    private static void Replace(IServiceCollection services, CircuitProbe probe, bool isContainer)
    {
        services.RemoveAll<ContainerEnvironment>();
        services.AddSingleton(new ContainerEnvironment(isContainer));
        services.AddSingleton(probe);
        services.AddScoped<CircuitHandler, ProbeHandler>();
    }

    /// <summary>Speaks as much of the protocol as starting a circuit needs; see "blazorpack" in ASP.NET Core.</summary>
    private static async Task<ClientWebSocket> OpenCircuit(Uri address, string host, string? header)
    {
        ClientWebSocket socket = new();
        if(header is not null)
        {
            socket.Options.SetRequestHeader(header, "for=10.0.0.5");
        }

        await socket.ConnectAsync(new Uri($"ws://{host}:{address.Port}/_blazor"), TestContext.Current.CancellationToken);
        await Send(socket, Encoding.UTF8.GetBytes("{\"protocol\":\"blazorpack\",\"version\":1}\u001e"));
        string page = $"http://{host}:{address.Port}/";
        await Call(socket, "StartCircuit", page, page, "[]", "");

        // The first call of the circuit proves that it is running.
        await WaitFor(socket, "JS.BeginInvokeJS");

        // The handlers are created with the first update of the components.
        await Call(socket, "UpdateRootComponents", "{\"batchId\":1,\"operations\":[]}", "");
        return socket;
    }

    private static Task Call(ClientWebSocket socket, string method, params string[] arguments)
    {
        byte[] message = [0x95, 0x01, 0x80, 0xC0, .. Text(method), (byte)(0x90 + arguments.Length), .. arguments.SelectMany(Text)];
        // A longer message would need a longer prefix.
        Assert.InRange(message.Length, 1, 127);
        return Send(socket, [(byte)message.Length, .. message]);
    }

    private static Task Send(ClientWebSocket socket, byte[] data) => socket.SendAsync(data, WebSocketMessageType.Binary, true, TestContext.Current.CancellationToken);

    /// <summary>The server may send several answers together or split them.</summary>
    private static async Task WaitFor(ClientWebSocket socket, string expected)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        byte[] buffer = new byte[4096];
        StringBuilder received = new();
        while (!received.ToString().Contains(expected, StringComparison.Ordinal))
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, timeout.Token);
            Assert.NotEqual(WebSocketMessageType.Close, result.MessageType);
            received.Append(Encoding.Latin1.GetString(buffer, 0, result.Count));
        }
    }

    private static byte[] Text(string value) => [0xD9, (byte)value.Length, .. Encoding.ASCII.GetBytes(value)];

    private sealed class CircuitProbe
    {
        public TaskCompletionSource<IFeedbackManager> Manager { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Created in the scope of the circuit, like the view models.</summary>
    private sealed class ProbeHandler : CircuitHandler
    {
        public ProbeHandler(CircuitProbe probe, IFeedbackManager manager) => probe.Manager.TrySetResult(manager);
    }

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}
