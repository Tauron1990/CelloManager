// ReSharper disable All
using System.Collections.Immutable;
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

public sealed class DeliveryRequestTests
{
    private const string Orders = "/api/order-manager";
    private static readonly SpoolData First = SpoolData.New("50", "Matt", 2, 5);
    private static readonly SpoolData Second = SpoolData.New("60", "Matt", 1, 5);

    [Fact]
    public async Task ClientProxy_BooksTheDeliveredAmountsOnce()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolRepository repository = factory.Services.GetRequiredService<SpoolRepository>();
        PendingOrder order = await StoreOrder(repository);
        OrderManagerApi client = new(null!, CreateProxy(factory));
        ImmutableList<DeliveredSpool> delivered = [new(First.Id, 1), new(Second.Id, 0)];

        Assert.True(await client.CompledOrder(order, false, delivered));
        Assert.False(await client.CompledOrder(order, false, delivered));

        Assert.Equal(3, repository.LookUp(First.Id).Value.Amount.Value);
        Assert.Equal(1, repository.LookUp(Second.Id).Value.Amount.Value);
    }

    [Fact]
    public async Task RequestWithoutDeliveredAmounts_BooksTheOrderedOnes()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolRepository repository = factory.Services.GetRequiredService<SpoolRepository>();
        PendingOrder order = await StoreOrder(repository);

        // An outdated client does not know the property at all.
        string json = Serialize(order).Replace(",\"delivered\":null", string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("delivered", json, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.OK, await Post(factory, json));
        Assert.Equal(6, repository.LookUp(First.Id).Value.Amount.Value);
        Assert.Equal(5, repository.LookUp(Second.Id).Value.Amount.Value);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[null]")]
    [InlineData("""[{"spoolId":"FIRST","amount":1}]""")]
    [InlineData("""[{"spoolId":"FIRST","amount":1},{"spoolId":"FIRST","amount":1}]""")]
    [InlineData("""[{"spoolId":"FIRST","amount":1},{"spoolId":"SECOND","amount":1},{"spoolId":"810843a9-a195-45eb-859d-2def0b8b059d","amount":1}]""")]
    [InlineData("""[{"spoolId":"FIRST","amount":1},{"amount":1}]""")]
    [InlineData("""[{"spoolId":"FIRST","amount":1},{"spoolId":"SECOND"}]""")]
    [InlineData("""[{"spoolId":"FIRST","amount":1},{"spoolId":"SECOND","amount":-1}]""")]
    public async Task InvalidDelivery_ReturnsBadRequestAndKeepsTheOrder(string delivered)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolRepository repository = factory.Services.GetRequiredService<SpoolRepository>();
        PendingOrder order = await StoreOrder(repository);
        string invalid = delivered.Replace("FIRST", First.Id.Value.ToString(), StringComparison.Ordinal)
                                  .Replace("SECOND", Second.Id.Value.ToString(), StringComparison.Ordinal);
        string json = Serialize(order).Replace("\"delivered\":null", $"\"delivered\":{invalid}", StringComparison.Ordinal);
        Assert.Contains(invalid, json, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.BadRequest, await Post(factory, json));

        Assert.Equal(2, repository.LookUp(First.Id).Value.Amount.Value);
        Assert.Equal(1, repository.LookUp(Second.Id).Value.Amount.Value);
        Assert.Equal(HttpStatusCode.OK, await Post(factory, Serialize(order)));
    }

    private static async Task<PendingOrder> StoreOrder(SpoolRepository repository)
    {
        await repository.UpdateSpool(First);
        await repository.UpdateSpool(Second);
        PendingOrder order = PendingOrder.New([First, Second], _ => 4);
        await repository.AddOrder(order);
        return order;
    }

    private static async Task<HttpStatusCode> Post(IsolatedHostFactory factory, string json)
    {
        using HttpClient client = factory.CreateClient();
        using StringContent content = new(json, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await client.PostAsync($"{Orders}/compled", content, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static string Serialize(PendingOrder order) => JsonSerializer.Serialize(new CompledOrderRequest(order, false), CreateClientOptions());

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
