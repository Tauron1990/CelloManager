using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Data;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.DependencyInjection;
using Observables.RestAPI;
using Xunit;

// ReSharper disable SuspiciousTypeConversion.Global

namespace CelloManager.UI.Hosting.Tests;

public sealed class FailureStatusCodeTests
{
    private const string Orders = "/api/order-manager";
    private const string Spools = "/api/spoolmanager";
    private static readonly SpoolData Spool = SpoolData.New("50", "Matt", 2, 5);
    private static readonly ErrorMessage Failure = new("Import", "Datensatz 2 ist ungültig");

    [Theory]
    [InlineData("import")]
    [InlineData("legacyImport")]
    public async Task FailedImport_ReturnsUnprocessableContentWithTheError(string route)
    {
        await using IsolatedHostFactory factory = CreateFactory(Failure);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await Post(client, $"{Spools}/{route}", "file", "text/plain");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(Failure.Name, body.RootElement.GetProperty("name").GetString());
        Assert.Equal(Failure.Message, body.RootElement.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("import")]
    [InlineData("legacyImport")]
    public async Task BlankImport_ReturnsUnprocessableContent(string route)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await Post(client, $"{Spools}/{route}", " ", "text/plain");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Theory]
    [InlineData("import")]
    [InlineData("legacyImport")]
    public async Task SuccessfulImport_ReturnsOk(string route)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await Post(client, $"{Spools}/{route}", "file", "text/plain");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ClientProxy_ReturnsTheImportErrorInsteadOfThrowing()
    {
        await using IsolatedHostFactory factory = CreateFactory(Failure);
        SpoolManagerApi client = new(eventApiConnection: null!, CreateProxy<ISpoolManagerApi>(factory, Spools));

        Assert.Equal(Failure, await client.ImportFromJson("file"));
        Assert.Equal(Failure, await client.ImportFromLegacy("file"));
    }

    [Fact]
    public async Task ClientProxy_ReturnsNullForASuccessfulImport()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolManagerApi client = new(eventApiConnection: null!, CreateProxy<ISpoolManagerApi>(factory, Spools));

        Assert.Null(await client.ImportFromJson("file"));
        Assert.Null(await client.ImportFromLegacy("file"));
    }

    [Fact]
    public async Task CompletingAnOrder_SucceedsOnceAndThenReturnsNotFound()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        PendingOrder order = await StoreOrder(factory);
        string json = JsonSerializer.Serialize(new CompledOrderRequest(order, SkipApplying: true), CreateClientOptions());

        using HttpResponseMessage first = await Post(client, $"{Orders}/compled", json);
        using HttpResponseMessage second = await Post(client, $"{Orders}/compled", json);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Theory]
    [InlineData("""{"skipApplying":true}""")]
    [InlineData("""{"order":null,"skipApplying":true}""")]
    [InlineData("""{"order":{"spools":[],"time":"2026-12-29T00:00:00+00:00"},"skipApplying":true}""")]
    [InlineData("""{"order":{"id":"810843a9-a195-45eb-859d-2def0b8b059d","time":"2026-12-29T00:00:00+00:00"},"skipApplying":true}""")]
    public async Task CompletionWithIncompleteOrder_ReturnsBadRequest(string json)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await Post(client, $"{Orders}/compled", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OrderManagerAndClientProxy_ReportWhetherTheOrderWasCompleted()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        OrderManagerApi client = new(events: null!, CreateProxy<IOrderManagerApi>(factory, Orders));

        foreach (IOrderManager manager in new[] { client, factory.Services.GetRequiredService<IOrderManager>() })
        {
            PendingOrder order = await StoreOrder(factory);
            Assert.True(await GetResult(manager.CompledOrder(order, skipApplying: true)));
            Assert.False(await GetResult(manager.CompledOrder(order, skipApplying: true)));
        }
    }

    // Accepts the plain Task as well, so that this file compiles before the contract returns the result.
    private static async Task<bool> GetResult(Task completion)
    {
        await completion;
        return await Assert.IsAssignableFrom<Task<bool>>(completion);
    }

    private static async Task<PendingOrder> StoreOrder(IsolatedHostFactory factory)
    {
        PendingOrder order = PendingOrder.New([Spool], spool => spool.Amount);
        await factory.Services.GetRequiredService<SpoolRepository>().AddOrder(order);
        return order;
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path, string body, string mediaType = "application/json")
    {
        using StringContent content = new(body, Encoding.UTF8, mediaType);
        return await client.PostAsync(path, content, TestContext.Current.CancellationToken);
    }

    private static T CreateProxy<T>(IsolatedHostFactory factory, string path)
        => RestService.For<T>(
            new Uri(factory.Server.BaseAddress, path).AbsoluteUri,
            new RestApiSettings
            {
                ContentSerializer = new SystemTextJsonContentSerializer(CreateClientOptions()),
                HttpMessageHandlerFactory = factory.Server.CreateHandler,
            });

    // Mirrors the client's Program.cs and ClientCoreConfig.
    private static JsonSerializerOptions CreateClientOptions()
    {
        JsonSerializerOptions options = new()
                                        {
                                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                                            TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
                                        };
        options.Converters.Add(new VogenTypesFactory());
        return options;
    }

    private static IsolatedHostFactory CreateFactory(ErrorMessage? importResult = null)
    {
        ISpoolManager manager = DispatchProxy.Create<ISpoolManager, ImportingSpoolManager>();
        ((ImportingSpoolManager)manager).ImportResult = importResult;
        return new IsolatedHostFactory(manager);
    }

    private class ImportingSpoolManager : DispatchProxy
    {
        public ErrorMessage? ImportResult { get; set; }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name is nameof(ISpoolManager.ImportFromJson) or nameof(ISpoolManager.ImportFromLegacy)
                ? Task.FromResult(ImportResult)
                : throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}
