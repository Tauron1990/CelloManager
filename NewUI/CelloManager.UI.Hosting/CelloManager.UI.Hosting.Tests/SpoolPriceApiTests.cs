// ReSharper disable All
using System.Net;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Data;
using CelloManager.Data;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Observables.RestAPI;
using Xunit;

// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable AccessToDisposedClosure

namespace CelloManager.UI.Hosting.Tests;

public sealed class SpoolPriceApiTests
{
    private const string BasePath = "/api/spool-price-manager";

    [Fact]
    public async Task ClientProxy_StoresFindsAndChangesPrices()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        string address = new Uri(factory.Server.BaseAddress, BasePath).AbsoluteUri;
        SpoolPriceManagerApi client = new(null!, RestService.For<ISpoolPriceManagerApi>(address, CreateClientSettings(factory.Server.CreateHandler)));

        Assert.True(await client.Find("Matt") is Unit);

        PriceDefinition definition = PriceDefinition.New("Matt", 3.5, 10);
        await client.Update(definition);
        Assert.Equal(definition, await client.Find("Matt") is PriceDefinition stored ? stored : null);

        PriceDefinition changed = definition with { Price = 4 };
        await client.Update(changed);
        Assert.Equal(changed, await client.Find("Matt") is PriceDefinition updated ? updated : null);
    }

    [Fact]
    public async Task ForeignId_IsReplacedAndKeepsPriceCalculationAlive()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        await factory.Services.GetRequiredService<SpoolRepository>().UpdateSpool(SpoolData.New("50", "Matt", 1, 5));
        IObservable<SpoolPrice> total = factory.Services.GetRequiredService<ISpoolPriceManager>().CompledPrice;

        await PostPrice(client, Guid.CreateVersion7(), 3);
        await PostPrice(client, Guid.CreateVersion7(), 4);

        // 50 cm * 10 m * 1 spool * 4
        SpoolPrice result = await total.FirstAsync(price => price.Value == 20).ToTask(TestContext.Current.CancellationToken)
                                       .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(20, result);
        using IServiceScope scope = factory.Services.CreateScope();
        PriceDefinitionDb row = await scope.ServiceProvider.GetRequiredService<SpoolDataBase>().Prices.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(PriceDefinition.CreateId("Matt").ToString(), row.Id);
    }

    [Fact]
    public async Task ParallelUpdatesOfANewPrice_AllSucceed()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        await Task.WhenAll(Enumerable.Range(1, 8).Select(price => PostPrice(client, Guid.CreateVersion7(), price)));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"id":"810843a9-a195-45eb-859d-2def0b8b059d","price":3,"lenght":10}""")]
    [InlineData("""{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"Matt","lenght":10}""")]
    [InlineData("""{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"Matt","price":3}""")]
    [InlineData("""{"id":"810843a9-a195-45eb-859d-2def0b8b059d","name":"Matt","price":-5,"lenght":10}""")]
    public async Task IncompleteOrInvalidPrice_ReturnsBadRequest(string json)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await Post(client, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task PostPrice(HttpClient client, Guid id, int price)
    {
        using HttpResponseMessage response = await Post(client, $$"""{"id":"{{id}}","name":"Matt","price":{{price}},"lenght":10}""");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> Post(HttpClient client, string json)
    {
        using StringContent content = new(json, Encoding.UTF8, "application/json");
        return await client.PostAsync($"{BasePath}/update", content, TestContext.Current.CancellationToken);
    }

    // Mirrors the client's Program.cs and ClientCoreConfig.
    private static RestApiSettings CreateClientSettings(Func<HttpMessageHandler> handlerFactory)
    {
        JsonSerializerOptions options = new()
                                        {
                                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                                            TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
                                        };
        options.Converters.Add(new VogenTypesFactory());
        return new RestApiSettings { ContentSerializer = new SystemTextJsonContentSerializer(options), HttpMessageHandlerFactory = handlerFactory };
    }

    private static IsolatedHostFactory CreateFactory() => new(DispatchProxy.Create<ISpoolManager, UnusedSpoolManager>());

    private class UnusedSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}");
    }
}