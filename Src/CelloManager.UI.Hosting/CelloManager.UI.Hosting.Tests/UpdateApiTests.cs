// ReSharper disable All

using System.Net;
using System.Reactive.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Logic.Updates;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy against the real endpoints. The host does not run in an installation here.</summary>
public sealed class UpdateApiTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);

    [Fact]
    public async Task ResultOfACheckArrivesInEveryBrowser()
    {
        FakeReleaseSource releases = new(FakeReleaseSource.Release("99.10.0"));
        await using IsolatedHostFactory factory = CreateFactory(releases);
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));

        UpdateStatus first = await Next(reader, _ => true);
        Assert.Equal(typeof(Program).Assembly.GetName().Version!.ToString(3), first.InstalledVersion);
        Assert.Null(first.Available);

        await CreateProxy(factory.Server).Check();

        UpdateStatus second = await Next(reader, status => status.Available is not null);
        Assert.Equal(("99.10.0", UpdateObstacle.NotStartedByScript), (second.Available!.Version, second.Obstacle));
        Assert.NotNull(second.LastCheck);
        Assert.Equal(1, releases.Requests);
    }

    [Fact]
    public async Task RejectedInstallationReachesTheClientWithItsReason()
    {
        await using IsolatedHostFactory factory = CreateFactory(new FakeReleaseSource(FakeReleaseSource.Release("99.10.0")));
        IUpdateManager updates = CreateProxy(factory.Server);
        await updates.Check();

        ErrorMessage? error = await updates.Install();

        Assert.Contains("CelloManager starten.cmd", error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DisabledUpdatesSendNoRequestAndReachTheClientWithTheReason()
    {
        FakeReleaseSource releases = new(FakeReleaseSource.Release("99.10.0"));
        await using IsolatedHostFactory isolated = CreateFactory(releases);
        await using WebApplicationFactory<Program> factory = Configure(isolated, "false");
        using HttpClient client = factory.CreateClient();
        IUpdateManager updates = CreateProxy(factory.Server);

        await updates.Check();
        ErrorMessage? error = await updates.Install();

        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        UpdateStatus status = await Next(reader, _ => true);
        Assert.Contains("abgeschaltet", error?.Message, StringComparison.Ordinal);
        Assert.Equal((error?.Message, null, null), (status.InstallError, status.Available, status.LastCheck));
        Assert.Equal(0, releases.Requests);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public async Task RegularCheckRunsOnlyIfUpdatesAreEnabled(string? enabled, bool isExpected)
    {
        await using IsolatedHostFactory isolated = CreateFactory(new FakeReleaseSource());
        await using WebApplicationFactory<Program> factory = Configure(isolated, enabled);

        Assert.Equal(isExpected, factory.Services.GetServices<IHostedService>().OfType<UpdateCheckService>().Any());

        // Confirms the first start of an update that was started before.
        Assert.Contains(factory.Services.GetServices<IHostedService>(), service => service is InstallationStartUp);
    }

    // Otherwise a typing error would leave the updates enabled without a notice.
    [Fact]
    public async Task InvalidSettingPreventsTheStart()
    {
        await using IsolatedHostFactory isolated = CreateFactory(new FakeReleaseSource());
        await using WebApplicationFactory<Program> factory = Configure(isolated, "nein");

        Exception error = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains("Update:Enabled", error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("check")]
    [InlineData("install")]
    public async Task ReadingRequestsAndForeignWebsitesTriggerNothing(string action)
    {
        FakeReleaseSource releases = new();
        await using IsolatedHostFactory factory = CreateFactory(releases);
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage foreign = new(HttpMethod.Post, "/api/update-manager/" + action);
        foreign.Headers.Add("Origin", "http://evil.example");

        using HttpResponseMessage read = await client.GetAsync("/api/update-manager/" + action, TestContext.Current.CancellationToken);
        using HttpResponseMessage rejected = await client.SendAsync(foreign, TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.MethodNotAllowed, HttpStatusCode.Forbidden), (read.StatusCode, rejected.StatusCode));
        Assert.Equal(0, releases.Requests);
    }

    // Otherwise a browser may combine files of two versions after an update.
    [Theory]
    [InlineData("/")]
    [InlineData("/options/update")]
    [InlineData("/client.css")]
    [InlineData("/_framework/blazor.webassembly.js")]
    [InlineData("/service-worker.js")]
    public async Task BrowserAsksForChangedFiles(string path)
    {
        await using IsolatedHostFactory factory = CreateFactory(new FakeReleaseSource());
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoCache);
    }

    private static async Task<UpdateStatus> Next(StreamReader reader, Predicate<UpdateStatus> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        while (true)
        {
            if(await reader.ReadLineAsync(timeout.Token) != $"event: {SsEventNames.UpdateStatus}") continue;

            string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
            UpdateStatus status = JsonSerializer.Deserialize(data, (JsonTypeInfo<UpdateStatus>)options.GetTypeInfo(typeof(UpdateStatus)))!;
            if(condition(status)) return status;
        }
    }

    // Uses the real registration, so that the base path of the client is covered as well.
    private static IUpdateManager CreateProxy(TestServer server)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, server.BaseAddress.AbsoluteUri);
        services.AddTransient(provider => new RestApiSettings
                                          {
                                              ContentSerializer = new SystemTextJsonContentSerializer(provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value),
                                              HttpMessageHandlerFactory = server.CreateHandler,
                                          });
        services.AddSingleton<IEventApi>(_ => null!);
        return services.BuildServiceProvider().GetRequiredService<IUpdateManager>();
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private static WebApplicationFactory<Program> Configure(IsolatedHostFactory factory, string? enabled)
        => factory.WithWebHostBuilder(builder =>
                                      {
                                          if(enabled is not null) builder.UseSetting("Update:Enabled", enabled);
                                      });

    private static IsolatedHostFactory CreateFactory(FakeReleaseSource releases) => new(DispatchProxy.Create<ISpoolManager, SilentSpoolManager>(), releases: releases);

    private class SilentSpoolManager : DispatchProxy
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
