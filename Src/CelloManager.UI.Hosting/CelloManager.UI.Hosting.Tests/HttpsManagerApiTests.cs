// ReSharper disable All

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CelloManager.UI.Hosting.Client;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager.Services;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The path of a change from the client to the settings of the server.</summary>
public sealed class HttpsManagerApiTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ServerPcChangesTheSettingsAndReceivesTheReasonOfARejection()
    {
        await using HttpsHost host = HttpsHost.StartInMemory();
        using HttpClient client = host.CreateClient();

        using HttpResponseMessage rejected = await client.PutAsJsonAsync("/api/https-manager/turn-on", new HttpsInput(5443, Path.Combine(Path.GetTempPath(), "fehlt.pfx"), null, "streng-geheim-4711"), Token);
        string reason = await rejected.Content.ReadAsStringAsync(Token);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, rejected.StatusCode);
        Assert.Contains("fehlt.pfx", reason, StringComparison.Ordinal);
        Assert.Contains("\"CertificateFile\"", reason, StringComparison.Ordinal);
        Assert.DoesNotContain("streng-geheim", reason, StringComparison.Ordinal);
        Assert.False(host.Server.CurrentStatus.Settings.IsEnabled);

        using HttpResponseMessage accepted = await client.PutAsJsonAsync("/api/https-manager/turn-on", new HttpsInput(5443), Token);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(new HttpsSettings(true, 5443), host.Server.CurrentStatus.Settings);
        using HttpResponseMessage off = await client.PutAsync("/api/https-manager/turn-off", null, Token);
        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        Assert.False(host.Server.CurrentStatus.Settings.IsEnabled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChangesFromElsewhereAreRejected(bool isContainer)
    {
        await using HttpsHost host = HttpsHost.StartInMemory(isContainer);
        if(!isContainer) (host.Connection.Local, host.Connection.Remote) = (FakeConnectionFilter.Server, HttpsHost.OtherComputer);
        using HttpClient client = host.CreateClient();

        HttpResponseMessage[] responses =
        [
            await client.PutAsJsonAsync("/api/https-manager/turn-on", new HttpsInput(5443), Token),
            await client.PutAsync("/api/https-manager/turn-off", null, Token),
            await client.PutAsync("/api/https-manager/allow-http/false", null, Token),
            await client.PostAsync("/api/https-manager/create-root-certificate", null, Token),
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode));
        Assert.Equal(new HttpsSettings(), host.Server.CurrentStatus.Settings);
    }

    [Fact]
    public async Task ChangesAreNoPlainGetRequests()
    {
        await using HttpsHost host = HttpsHost.StartInMemory();
        using HttpClient client = host.CreateClient();

        foreach (string path in new[] { "turn-on", "turn-off", "allow-http/false", "create-root-certificate" })
        {
            using HttpResponseMessage response = await client.GetAsync($"/api/https-manager/{path}", Token);
            Assert.InRange((int)response.StatusCode, 400, 499);
        }
    }

    /// <summary>The client sends and reads what the server expects and answers.</summary>
    [Fact]
    public async Task ClientPassesTheOutcomeOn()
    {
        using AnsweringHandler handler = new();
        using HttpClient http = new(handler) { BaseAddress = new Uri("http://localhost/") };
        ServiceCollection services = new();
        ClientCoreConfig.Config(services, "http://localhost/");
        services.AddOptions<JsonSerializerOptions>().Configure(options =>
                                                                {
                                                                    options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                                                                    options.TypeInfoResolver = SerializerContext.Instance;
                                                                });
        Assert.Contains(services, service => service.ServiceType == typeof(IHttpsManager) && service.Lifetime == ServiceLifetime.Scoped);
        await using ServiceProvider provider = services.BuildServiceProvider();
        IHttpsManagerApi api = Observables.RestAPI.RestService.For<IHttpsManagerApi>(http, provider.GetRequiredService<Observables.RestAPI.RestApiSettings>());
        HttpsManagerApi manager = new(null!, api);

        handler.Answer = (HttpStatusCode.OK, "{\"outcome\":\"Done\"}");
        Assert.Equal(HttpsResult.Done, await manager.SetAllowHttp(false));
        Assert.Equal(("PUT", "/allow-http/false"), (handler.Method, handler.Path.ToLowerInvariant()));
        handler.Answer = (HttpStatusCode.UnprocessableEntity, "{\"outcome\":\"Rejected\",\"reason\":\"Grund\",\"field\":\"Password\"}");
        Assert.Equal(HttpsResult.Rejected("Grund", HttpsField.Password), await manager.TurnOn(new HttpsInput(5001, "C:\\x.pfx", null, "p")));
        Assert.Contains("\"port\":5001", handler.Body, StringComparison.Ordinal);
        handler.Answer = (HttpStatusCode.Forbidden, "{\"outcome\":\"Forbidden\"}");
        Assert.Equal(HttpsResult.Forbidden, await manager.CreateRootCertificate());
    }

    private sealed class AnsweringHandler : HttpMessageHandler
    {
        public (HttpStatusCode Status, string Body) Answer { get; set; }

        public string Method { get; private set; } = string.Empty;

        public string Path { get; private set; } = string.Empty;

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            (Method, Path, Body) = (request.Method.Method, request.RequestUri!.AbsolutePath, request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(Answer.Status) { Content = new StringContent(Answer.Body, System.Text.Encoding.UTF8, "application/json"), RequestMessage = request };
        }
    }
}
