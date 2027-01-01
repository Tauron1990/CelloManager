// ReSharper disable All

using System.Net;
using System.Reactive.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy against the real endpoints and disposable databases.</summary>
public sealed class DatabaseCareApiTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task ValuesAndResultArriveInEveryBrowser()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await OpenEvents(client);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        IDatabaseCareManager care = CreateProxy(factory.Server);
        Assert.Equal(new DatabaseCareStatus(), await Next(reader, _ => true));

        await care.Measure();
        DatabaseCareStatus measured = await Next(reader, status => status.Usage is not null);
        Assert.InRange(measured.Usage!.Size, 50_000, 5_000_000);

        // Does not wait for the end, because the client gives up after ten seconds.
        EntityId run = EntityId.CreateNew();
        Assert.Null(await care.Compact(run));
        DatabaseCareStatus finished = await Next(reader, status => status is { IsCompacting: false, LastCompaction: not null });
        Assert.Equal(run, finished.LastCompaction!.RunId);
        Assert.Empty(finished.LastCompaction.Failures);

        // A browser that was disconnected meanwhile reads the same state.
        using HttpResponseMessage later = await OpenEvents(client);
        using StreamReader laterReader = new(await later.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        DatabaseCareStatus repeated = await Next(laterReader, _ => true);
        Assert.Equal((finished.Usage, run), (repeated.Usage, repeated.LastCompaction?.RunId));
    }

    [Fact]
    public async Task RejectionReachesTheClientWithItsReason()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        IDatabaseCareManager care = CreateProxy(factory.Server);

        using IDisposable update = factory.Services.GetRequiredService<BackgroundWork>().Begin(BackgroundWorkKind.Update);

        ErrorMessage? error = await care.Compact(EntityId.CreateNew());

        Assert.Contains("Update", error?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadingRequestsForeignWebsitesAndInvalidIdsTriggerNothing()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        string compact = $"/api/database-care-manager/compact/{EntityId.CreateNew().Value}";

        Assert.Equal(HttpStatusCode.MethodNotAllowed, await Send(HttpMethod.Get, compact));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, await Send(HttpMethod.Get, "/api/database-care-manager/measure"));
        Assert.Equal(HttpStatusCode.Forbidden, await Send(HttpMethod.Post, compact, "http://evil.example"));
        Assert.Equal(HttpStatusCode.Forbidden, await Send(HttpMethod.Post, "/api/database-care-manager/measure", "http://evil.example"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Post, "/api/database-care-manager/compact/nothing"));
        Assert.Equal(HttpStatusCode.BadRequest, await Send(HttpMethod.Post, $"/api/database-care-manager/compact/{Guid.Empty}"));

        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Equal(new DatabaseCareStatus(), await factory.Services.GetRequiredService<IDatabaseCareManager>().Status.FirstAsync());

        async Task<HttpStatusCode> Send(HttpMethod method, string path, string? origin = null)
        {
            using HttpRequestMessage request = new(method, path);
            if(origin is not null) request.Headers.Add("Origin", origin);
            using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            return response.StatusCode;
        }
    }

    private static async Task<HttpResponseMessage> OpenEvents(HttpClient client)
        => await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);

    private static async Task<DatabaseCareStatus> Next(StreamReader reader, Predicate<DatabaseCareStatus> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        while (true)
        {
            if(await reader.ReadLineAsync(timeout.Token) != $"event: {SsEventNames.DatabaseCare}") continue;

            string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
            DatabaseCareStatus status = JsonSerializer.Deserialize(data, (JsonTypeInfo<DatabaseCareStatus>)options.GetTypeInfo(typeof(DatabaseCareStatus)))!;
            if(condition(status)) return status;
        }
    }

    // Uses the real registration, so that the base path of the client is covered as well.
    private static IDatabaseCareManager CreateProxy(TestServer server)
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
        return services.BuildServiceProvider().GetRequiredService<IDatabaseCareManager>();
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private static IsolatedHostFactory CreateFactory() => new(DispatchProxy.Create<ISpoolManager, SilentSpoolManager>());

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
