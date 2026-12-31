// ReSharper disable All

using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Covers the routes, the request checks and the failed export of the spool manager.</summary>
public sealed class SpoolManagerContractTests
{
    private const string Base = "/api/spool-manager";
    private const string Id = "810843a9-a195-45eb-859d-2def0b8b059d";
    private const string Spool = $$"""{"id":"{{Id}}","name":"50","category":"Matt","amount":2,"needAmount":5}""";
    private static readonly ErrorMessage Failure = new("Export", "Der Bestand ist nicht lesbar");

    public static TheoryData<string, string> IncompleteSpools
    {
        get
        {
            TheoryData<string, string> data = [];
            foreach (string route in new[] { "create", "decrement", "increment" })
            {
                data.Add(route, "null");
                data.Add(route, "{}");
                data.Add(route, $$"""{"id":"{{Id}}","category":"Matt","amount":2,"needAmount":5}""");
                data.Add(route, $$"""{"id":"{{Id}}","name":"50","amount":2,"needAmount":5}""");
                data.Add(route, $$"""{"id":"{{Id}}","name":"50","category":"Matt","needAmount":5}""");
                data.Add(route, $$"""{"id":"{{Id}}","name":"50","category":"Matt","amount":2}""");
                if(route != "create")
                {
                    data.Add(route, """{"name":"50","category":"Matt","amount":2,"needAmount":5}""");
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(IncompleteSpools))]
    public async Task IncompleteSpool_ReturnsBadRequestWithoutCallingTheManager(string route, string json)
    {
        (HttpStatusCode status, _, FakeManager manager) = await Send(HttpMethod.Post, $"{Base}/{route}", json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Empty(manager.Calls);
    }

    [Theory]
    [InlineData("create", Spool, nameof(ISpoolManager.CreateSpool))]
    [InlineData("create", """{"name":"50","category":"Matt","amount":2,"needAmount":5}""", nameof(ISpoolManager.CreateSpool))]
    [InlineData("create", """{"name":"50","category":"Matt","amount":2,"needAmount":-1}""", nameof(ISpoolManager.CreateSpool))]
    [InlineData("decrement", Spool, nameof(ISpoolManager.RunDecrement))]
    [InlineData("increment", Spool, nameof(ISpoolManager.RunIncrement))]
    [InlineData("validate", """{"name":"50","category":"Matt"}""", nameof(ISpoolManager.ValidateName))]
    [InlineData("validate", "{}", nameof(ISpoolManager.ValidateName))]
    [InlineData("validate-modify", $$"""{"old":{{Spool}},"name":"60","category":"Matt"}""", nameof(ISpoolManager.ValidateModifyName))]
    [InlineData("update", $$"""{"oldData":{{Spool}},"amount":7,"needAmount":5}""", nameof(ISpoolManager.UpdateSpool))]
    [InlineData("import", "file", nameof(ISpoolManager.ImportFromJson))]
    [InlineData("legacy-import", "file", nameof(ISpoolManager.ImportFromLegacy))]
    public async Task CompleteRequest_ReachesTheManager(string route, string body, string expectedCall)
    {
        HttpMethod method = route == "update" ? HttpMethod.Patch : HttpMethod.Post;
        (HttpStatusCode status, _, FakeManager manager) = await Send(method, $"{Base}/{route}", body);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(expectedCall, Assert.Single(manager.Calls));
    }

    [Theory]
    [InlineData($"can-delete/{Id}", nameof(ISpoolManager.CanDelete))]
    [InlineData("exist?name=50&category=Matt", nameof(ISpoolManager.Exist))]
    [InlineData("export", nameof(ISpoolManager.ExportToJson))]
    public async Task Query_ReachesTheManager(string route, string expectedCall)
    {
        (HttpStatusCode status, _, FakeManager manager) = await Send(HttpMethod.Get, $"{Base}/{route}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(expectedCall, Assert.Single(manager.Calls));
    }

    [Theory]
    [InlineData("exist")]
    [InlineData("exist?name=50")]
    [InlineData("exist?category=Matt")]
    public async Task IncompleteExistQuery_ReturnsBadRequest(string route)
    {
        (HttpStatusCode status, _, FakeManager manager) = await Send(HttpMethod.Get, $"{Base}/{route}");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Empty(manager.Calls);
    }

    [Theory]
    [InlineData("GET", "/api/spoolmanager/export")]
    [InlineData("POST", "/api/spoolmanager/delete")]
    [InlineData("GET", $"{Base}/canDelete/{Id}")]
    [InlineData("POST", $"{Base}/validateModify")]
    [InlineData("POST", $"{Base}/legacyImport")]
    [InlineData("GET", "/api/order-manager/")]
    public async Task RemovedRoute_ReturnsNotFound(string method, string path)
    {
        (HttpStatusCode status, _, FakeManager manager) = await Send(new HttpMethod(method), path, method == "POST" ? Spool : null);

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Empty(manager.Calls);
    }

    [Fact]
    public async Task FailedExport_ReturnsUnprocessableContentWithTheError()
    {
        (HttpStatusCode status, string body, _) = await Send(HttpMethod.Get, $"{Base}/export", exportResult: Failure);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        using JsonDocument json = JsonDocument.Parse(body);
        Assert.Equal(Failure.Name, json.RootElement.GetProperty("name").GetString());
        Assert.Equal(Failure.Message, json.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ClientProxy_ReturnsTheExportOrItsError()
    {
        Assert.True(await Export("[]") is string and "[]");
        Assert.True(await Export(Failure) is ErrorMessage error && error == Failure);
    }

    [Fact]
    public async Task ClientRegistration_ReachesEveryRoute()
    {
        FakeManager fake = CreateManager("[]", out ISpoolManager manager);
        await using IsolatedHostFactory factory = new(manager);
        ISpoolManager client = CreateRegisteredClient(factory);
        SpoolData spool = SpoolData.New("50", "Matt", 2, 5);

        Assert.True(await client.ValidateName(new ValidateNameRequest("50", "Matt")));
        Assert.True(await client.ValidateModifyName(new OldValidateNameRequest(spool, "60", "Matt")));
        Assert.True(await client.Exist("50", "Matt"));
        Assert.True(await client.CanDelete(spool.Id));
        Assert.True(await client.CreateSpool("50", "Matt", 2, 5));
        Assert.True(await client.UpdateSpool(spool, "60", "Matt", 2, 5));
        Assert.True(await client.Delete(spool.Id));
        await client.RunDecrement(spool);
        await client.RunIncrement(spool);
        Assert.Null(await client.ImportFromJson("file"));
        Assert.Null(await client.ImportFromLegacy("file"));
        await client.ExportToJson();

        Assert.Equal(12, fake.Calls.Distinct().Count());
    }

    private static async Task<ExportResult> Export(ExportResult result)
    {
        CreateManager(result, out ISpoolManager manager);
        await using IsolatedHostFactory factory = new(manager);
        return await CreateRegisteredClient(factory).ExportToJson();
    }

    // Uses the real registration, so that the base path of the client is covered as well.
    private static ISpoolManager CreateRegisteredClient(IsolatedHostFactory factory)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, factory.Server.BaseAddress.AbsoluteUri);
        services.AddTransient(provider => new RestApiSettings
                                          {
                                              ContentSerializer = new SystemTextJsonContentSerializer(provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value),
                                              HttpMessageHandlerFactory = factory.Server.CreateHandler,
                                          });
        services.AddSingleton<IEventApi>(_ => null!);
        return new SpoolManagerApi(null!, services.BuildServiceProvider().GetRequiredService<ISpoolManagerApi>());
    }

    // Mirrors the client's Program.cs.
    private static void ConfigureClientOptions(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance);
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
    }

    private static async Task<(HttpStatusCode Status, string Body, FakeManager Manager)> Send(HttpMethod method, string path, string? body = null, ExportResult? exportResult = null)
    {
        FakeManager fake = CreateManager(exportResult ?? "[]", out ISpoolManager manager);
        await using IsolatedHostFactory factory = new(manager);
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(method, path);
        if(body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), fake);
    }

    private static FakeManager CreateManager(ExportResult exportResult, out ISpoolManager manager)
    {
        manager = DispatchProxy.Create<ISpoolManager, FakeManager>();
        FakeManager fake = (FakeManager)(object)manager;
        fake.ExportResult = exportResult;
        return fake;
    }

    private class FakeManager : DispatchProxy
    {
        public List<string> Calls { get; } = [];

        public ExportResult ExportResult { get; set; }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Calls.Add(targetMethod!.Name);
            return targetMethod.Name switch
            {
                nameof(ISpoolManager.ExportToJson) => Task.FromResult(ExportResult),
                nameof(ISpoolManager.ImportFromJson) or nameof(ISpoolManager.ImportFromLegacy) => Task.FromResult<ErrorMessage?>(null),
                _ => targetMethod.ReturnType == typeof(Task<bool>) ? Task.FromResult(true) : Task.CompletedTask,
            };
        }
    }
}
