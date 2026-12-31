// ReSharper disable All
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

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the client proxy and incomplete requests against the real endpoints.</summary>
public sealed class CustomOrderApiTests
{
    private const string Orders = "/api/order-manager";
    private const string PlaceCustomOrder = $"{Orders}/place-custom-order";
    private const string Valid = """{"name":"50","category":"Matt","amount":1}""";
    private static readonly SpoolData Spool = SpoolData.New("50", "Matt", 2, 10);

    [Fact]
    public async Task ClientProxy_PlacesTheOrderAndReturnsIt()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolRepository repository = factory.Services.GetRequiredService<SpoolRepository>();
        OrderManagerApi client = new(null!, CreateProxy(factory));

        PendingOrder order = await client.PlaceCustomOrder([new("50", "Matt", 3), new("100", "Glanz", 32766)]);

        PendingOrder stored = repository.LookUpOrder(order.Id).Value;
        foreach (PendingOrder actual in new[] { order, stored })
        {
            Assert.Equal(
                [(SpoolData.CreateId("100", "Glanz"), "100", 32766), (Spool.Id, "50", 3)],
                actual.Spools.SelectMany(list => list.Spools).Select(spool => (spool.SpoolId, spool.Name.Value, spool.Amount.Value)).OrderBy(spool => spool.Item2));
        }
    }

    [Fact]
    public async Task ClientProxy_ReturnsTheMissingPositionsWithoutOrdering()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolRepository repository = factory.Services.GetRequiredService<SpoolRepository>();
        OrderManagerApi client = new(null!, CreateProxy(factory));

        Assert.Empty(await client.GetMissingPositions());
        await repository.UpdateSpool(Spool);

        Assert.Equal([new OrderPosition("50", "Matt", 8)], await client.GetMissingPositions());
        Assert.Equal([new OrderPosition("50", "Matt", 8)], await client.GetMissingPositions());
        await client.PlaceCustomOrder([new("50", "Matt", 8)]);
        Assert.Empty(await client.GetMissingPositions());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"positions":null}""")]
    [InlineData("""{"positions":[]}""")]
    [InlineData("""{"positions":[null]}""")]
    [InlineData("""{"positions":[VALID,{"category":"Matt","amount":1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":null,"category":"Matt","amount":1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"","category":"Matt","amount":1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"Matt","category":"Matt","amount":1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"60","amount":1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"60","category":"","amount":1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"60","category":"Matt"}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"60","category":"Matt","amount":0}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"60","category":"Matt","amount":-1}]}""")]
    [InlineData("""{"positions":[VALID,{"name":"60","category":"Matt","amount":32767}]}""")]
    [InlineData("""{"positions":[VALID,VALID]}""")]
    [InlineData("""{"positions":[VALID,{"name":"50/","category":"M att","amount":2}]}""")]
    public async Task InvalidPositions_ReturnBadRequestAndOrderNothing(string json)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await factory.Services.GetRequiredService<SpoolRepository>().UpdateSpool(Spool);

        Assert.Equal(HttpStatusCode.BadRequest, await Post(factory, json.Replace("VALID", Valid, StringComparison.Ordinal)));

        // An order that was placed nevertheless would reduce the missing amount.
        Assert.Equal([new OrderPosition("50", "Matt", 8)], await factory.Services.GetRequiredService<IOrderManager>().GetMissingPositions());
        Assert.Equal(HttpStatusCode.OK, await Post(factory, $$"""{"positions":[{{Valid}}]}"""));
    }

    private static async Task<HttpStatusCode> Post(IsolatedHostFactory factory, string json)
    {
        using HttpClient client = factory.CreateClient();
        using StringContent content = new(json, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await client.PostAsync(PlaceCustomOrder, content, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static IOrderManagerApi CreateProxy(IsolatedHostFactory factory)
        => RestService.For<IOrderManagerApi>(
            new Uri(factory.Server.BaseAddress, Orders).AbsoluteUri,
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

    private static IsolatedHostFactory CreateFactory() => new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}
