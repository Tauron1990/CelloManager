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
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy against the real endpoints.</summary>
public sealed class DocumentApiTests
{
    private static readonly SpoolData Spool = SpoolData.New("50", "Matt", 2, 5);

    [Fact]
    public async Task ClientProxy_ReturnsTheFilesOfTheServer()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider client = CreateClient(factory);
        IDocumentManager documents = client.GetRequiredService<IDocumentManager>();
        SpoolRepository repository = factory.Services.GetRequiredService<SpoolRepository>();
        PendingOrder order = PendingOrder.New([Spool], spool => spool.NeedAmount);
        await repository.UpdateSpool(Spool);
        await repository.AddOrder(order);

        AssertFile("Folienbestand-", await documents.CreateStockList());
        AssertFile("Inventurliste-", await documents.CreateCountList());
        AssertFile($"Bestellung-{order.Time.ToLocalTime():yyyy-MM-dd-HHmm}.pdf", await documents.CreateOrder(order.Id));
        AssertFile("Bestellungen-", await documents.CreateOrders());
    }

    [Fact]
    public async Task ClientProxy_ReturnsTheReasonForAMissingFile()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider client = CreateClient(factory);
        IDocumentManager documents = client.GetRequiredService<IDocumentManager>();

        AssertReason("Es gibt keine Folien.", await documents.CreateStockList());
        AssertReason("Es gibt keine Folien.", await documents.CreateCountList());
        AssertReason("Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.", await documents.CreateOrder(EntityId.CreateNew()));
        AssertReason("Es gibt keine offenen Bestellungen.", await documents.CreateOrders());
    }

    [Theory]
    [InlineData("stock-list")]
    [InlineData("count-list")]
    [InlineData("order/3b0b9b0e-52a5-4d5b-9b8a-0c7f6f1a2d11")]
    [InlineData("orders")]
    public async Task MissingData_IsUnprocessableWithTheReason(string path)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync($"/api/document-manager/{path}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        JsonElement error = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("message").GetString()));
    }

    [Fact]
    public async Task MalformedOrderId_IsABadRequest()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/api/document-manager/order/keine-id", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static void AssertFile(string name, PdfFileResult result)
    {
        PdfFile file = Assert.IsType<PdfFile>(result.Value);
        Assert.StartsWith(name, file.Name, StringComparison.Ordinal);
        Assert.EndsWith(".pdf", file.Name, StringComparison.Ordinal);
        Assert.StartsWith("%PDF-", Encoding.Latin1.GetString(file.Content), StringComparison.Ordinal);
    }

    private static void AssertReason(string reason, PdfFileResult result) => Assert.Equal(reason, Assert.IsType<ErrorMessage>(result.Value).Message);

    // Uses the real registration, so that the base path of the client is covered as well.
    private static ServiceProvider CreateClient(IsolatedHostFactory factory)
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
        return services.BuildServiceProvider();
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
