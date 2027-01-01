// ReSharper disable All

using System.Net;
using System.Net.Http.Json;
using System.Reactive.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Data;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy for feedback against the real endpoints and manager.</summary>
public sealed class FeedbackApiTests : IAsyncDisposable
{
    private const string Id = "810843a9-a195-45eb-859d-2def0b8b059d";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);
    private static readonly IPAddress Colleague = IPAddress.Parse("192.168.1.11");

    private readonly FakeConnectionFilter _connection = new();
    private readonly IsolatedHostFactory _isolated = new(DispatchProxy.Create<ISpoolManager, QuietSpoolManager>());
    private readonly List<IAsyncDisposable> _disposables = [];

    [Fact]
    public async Task ThePcOfTheServerCanDoEverything()
    {
        WebApplicationFactory<Program> factory = Start();
        IFeedbackManager client = CreateClient(factory);
        FeedbackSubmission submission = CreateSubmission("Text");

        Assert.Equal(FeedbackAccess.ServerPc, await client.GetAccess());
        Assert.Null(await client.Submit(submission));
        Assert.Equal(FeedbackResult.Done, await client.Update(submission.Id, FeedbackState.Accepted, "Kommt"));
        FeedbackEntry stored = Assert.Single(GetStored(factory));
        Assert.Equal((FeedbackState.Accepted, "Kommt", "Text"), (stored.State, stored.Answer, stored.Text));

        Assert.Equal(0, await client.CountExpiring(new FeedbackRetention(1)));
        Assert.Equal(FeedbackResult.Done, await client.SaveRetention(new FeedbackRetention(7)));
        Assert.Equal(FeedbackResult.Done, await client.Delete(submission.Id));
        Assert.Equal(FeedbackResult.NotFound, await client.Delete(submission.Id));
        Assert.Equal(FeedbackResult.NotFound, await client.Update(submission.Id, FeedbackState.Done, null));
        Assert.Empty(GetStored(factory));
    }

    [Fact]
    public async Task ColleaguesCanOnlyReadAndSubmit()
    {
        _connection.Remote = Colleague;
        _connection.Local = FakeConnectionFilter.Server;
        WebApplicationFactory<Program> factory = Start();
        IFeedbackManager client = CreateClient(factory);
        FeedbackSubmission submission = CreateSubmission("Text");

        Assert.Equal(FeedbackAccess.ReadOnly, await client.GetAccess());
        Assert.Null(await client.Submit(submission));
        Assert.Equal(FeedbackResult.Forbidden, await client.Update(submission.Id, FeedbackState.Done, null));
        Assert.Equal(FeedbackResult.Forbidden, await client.Delete(submission.Id));
        Assert.Equal(FeedbackResult.Forbidden, await client.SaveRetention(new FeedbackRetention(1)));
        Assert.Equal(FeedbackState.New, Assert.Single(GetStored(factory)).State);
    }

    [Theory]
    [InlineData("PUT", "update", $$"""{"id":"{{Id}}","state":"Done","answer":null}""")]
    [InlineData("PUT", "retention", """{"months":1}""")]
    [InlineData("DELETE", $"delete/{Id}", null)]
    public async Task ForbiddenChange_IsAnsweredWith403AndLogged(string method, string path, string? json)
    {
        WebApplicationFactory<Program> factory = Start();
        // Whatever the browser claims must not help.
        using HttpRequestMessage request = CreateRequest(method, path, json);
        request.Headers.Host = "localhost";
        request.Headers.Add("X-Forwarded-For", "127.0.0.1");
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        IChangeSet<LogEntry, EntityId> logged = await factory.Services.GetRequiredService<IServerLogManager>().Entries
                                                             .Where(changes => changes.Any(change => change.Current.Source.Contains("Feedback", StringComparison.Ordinal)))
                                                             .FirstAsync().Timeout(Limit);
        Assert.Contains(logged, change => change.Current.Severity == LogSeverity.Warning);
    }

    /// <summary>With this setting the framework replaces the address of the connection before the program runs.</summary>
    [Fact]
    public async Task ForwardedHeadersOfTheFramework_DoNotGrantAnything()
    {
        _connection.Remote = Colleague;
        _connection.Local = FakeConnectionFilter.Server;
        WebApplicationFactory<Program> factory = Start(builder => builder.UseSetting("FORWARDEDHEADERS_ENABLED", "true"));
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "127.0.0.1");

        Assert.Equal("\"Proxy\"", await client.GetStringAsync("/api/feedback-manager/access", TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(false, null, "\"ServerPc\"")]
    [InlineData(false, "Via", "\"Proxy\"")]
    [InlineData(true, null, "\"Container\"")]
    public async Task AccessNamesTheReason(bool isContainer, string? header, string expected)
    {
        WebApplicationFactory<Program> factory = _connection.Apply(_isolated, isContainer);
        _disposables.Add(factory);
        using HttpClient client = factory.CreateClient();
        if(header is not null)
        {
            client.DefaultRequestHeaders.Add(header, "1.1 proxy");
        }

        Assert.Equal(expected, await client.GetStringAsync("/api/feedback-manager/access", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReasonOfARejection_ReachesTheClient()
    {
        WebApplicationFactory<Program> factory = Start();
        IFeedbackManager client = CreateClient(factory);

        Assert.Equal("Bitte einen Text eingeben.", (await client.Submit(CreateSubmission(" ")))?.Message);
        Assert.Equal(
            FeedbackResult.Invalid("Es sind höchstens 1.000 Zeichen erlaubt."),
            await client.Update(EntityId.CreateNew(), FeedbackState.Done, new string('x', 1001)));
        Assert.Equal(FeedbackOutcome.Invalid, (await client.SaveRetention(new FeedbackRetention(121))).Outcome);
    }

    [Theory]
    [InlineData("POST", "submit", "{}")]
    [InlineData("POST", "submit", $$"""{"id":"{{Id}}","kind":"Problem","text":"x","name":null,"context":null}""")]
    [InlineData("POST", "submit", $$$"""{"id":"{{{Id}}}","kind":"Unknown","text":"x","name":null,"context":{"version":"","pageTitle":"","address":"","browser":"","messages":[]}}""")]
    [InlineData("PUT", "update", "{}")]
    [InlineData("PUT", "update", """{"state":"Done","answer":null}""")]
    [InlineData("PUT", "retention", "{}")]
    [InlineData("DELETE", "delete/no-id", null)]
    public async Task IncompleteRequest_IsRejected(string method, string path, string? json)
    {
        using HttpClient client = Start().CreateClient();
        using HttpRequestMessage request = CreateRequest(method, path, json);

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "submit", "{}")]
    [InlineData("PUT", "update", "{}")]
    [InlineData("PUT", "retention", """{"months":1}""")]
    [InlineData("DELETE", $"delete/{Id}", null)]
    public async Task ForeignWebsite_MayNotChangeAnything(string method, string path, string? json)
    {
        WebApplicationFactory<Program> factory = Start();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = CreateRequest(method, path, json);
        request.Headers.Add("Origin", "http://evil.example");

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ChangesArriveInEveryBrowser()
    {
        WebApplicationFactory<Program> factory = Start();
        IFeedbackManager manager = CreateClient(factory);
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        FeedbackSubmission submission = CreateSubmission("<b>Text</b>\nZeile 2");

        await manager.Submit(submission);
        Change<FeedbackEntry, EntityId> added = await ReadFeedback(reader);
        Assert.Equal((ChangeReason.Add, submission.Id, submission.Text), (added.Reason, added.Key, added.Current.Text));
        await manager.Update(submission.Id, FeedbackState.Done, "Fertig");
        Assert.Equal("Fertig", (await ReadFeedback(reader)).Current.Answer);
        await manager.Delete(submission.Id);
        Assert.Equal(ChangeReason.Remove, (await ReadFeedback(reader)).Reason);

        await manager.SaveRetention(new FeedbackRetention(7));
        Assert.Equal(new FeedbackRetention(7), await ReadEvent<FeedbackRetention>(reader, SsEventNames.FeedbackRetention));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (IAsyncDisposable disposable in Enumerable.Reverse(_disposables))
        {
            await disposable.DisposeAsync();
        }

        await _isolated.DisposeAsync();
    }

    private WebApplicationFactory<Program> Start(Action<Microsoft.AspNetCore.Hosting.IWebHostBuilder>? configure = null)
    {
        WebApplicationFactory<Program> factory = _connection.Apply(_isolated);
        _disposables.Add(factory);
        if(configure is not null)
        {
            factory = factory.WithWebHostBuilder(configure);
            _disposables.Add(factory);
        }

        return factory;
    }

    private static IReadOnlyList<FeedbackEntry> GetStored(WebApplicationFactory<Program> factory) => factory.Services.GetRequiredService<FeedbackRepository>().GetAll();

    private static FeedbackSubmission CreateSubmission(string text)
        => new(EntityId.CreateNew(), FeedbackKind.Problem, text, "Petra", new FeedbackContext("3.2.0", "Bestellungen", "/Orders", "Edge", []));

    private static HttpRequestMessage CreateRequest(string method, string path, string? json)
        => new(new HttpMethod(method), $"/api/feedback-manager/{path}")
           {
               Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
           };

    private static async Task<Change<FeedbackEntry, EntityId>> ReadFeedback(StreamReader reader)
        => Assert.Single(await ReadEvent<Change<FeedbackEntry, EntityId>[]>(reader, SsEventNames.Feedback));

    private static async Task<T> ReadEvent<T>(StreamReader reader, string name)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        while (await reader.ReadLineAsync(timeout.Token) != $"event: {name}")
        {
        }

        return JsonSerializer.Deserialize((await reader.ReadLineAsync(timeout.Token))!["data: ".Length..], (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T)))!;
    }

    // Uses the real registration, so that the base path of the client is covered as well.
    private IFeedbackManager CreateClient(WebApplicationFactory<Program> factory)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, factory.Server.BaseAddress.AbsoluteUri);
        Assert.Contains(services, service => service.ServiceType == typeof(IFeedbackManager) && service.ImplementationType == typeof(FeedbackManagerApi));
        services.AddTransient(provider => new RestApiSettings
                                          {
                                              ContentSerializer = new SystemTextJsonContentSerializer(provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value),
                                              HttpMessageHandlerFactory = factory.Server.CreateHandler,
                                          });
        ServiceProvider provider = services.BuildServiceProvider();
        _disposables.Add(provider);
        return new FeedbackManagerApi(null!, provider.GetRequiredService<IFeedbackManagerApi>());
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private class QuietSpoolManager : DispatchProxy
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
