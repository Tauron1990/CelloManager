// ReSharper disable All

using System.Net;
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
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxy for the order levels against the real endpoints.</summary>
public sealed class OrderLevelApiTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);
    private static readonly OrderLevelSettings Default = new([new(1, 1), new(3, 2), new(7, 3), new(10, 5)]);

    [Fact]
    public async Task SavedLevelsArriveInEveryBrowserAndDecideAboutOrders()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await factory.Services.GetRequiredService<SpoolRepository>().UpdateSpool(SpoolData.New("50", "Matt", 9, 10));
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
        Assert.Equal(Default.Levels, (await Next(reader)).Levels);
        await using ServiceProvider services = CreateClient(factory);

        Assert.Null(await CreateLevels(services).SaveSettings(new OrderLevelSettings([new(20, 7), new(1, 1)])));

        Assert.Equal([new OrderLevel(1, 1), new OrderLevel(20, 7)], (await Next(reader)).Levels);
        OrderManagerApi orders = new(null!, services.GetRequiredService<IOrderManagerApi>());
        Assert.Equal([new OrderPosition("50", "Matt", 1)], await orders.GetMissingPositions());
    }

    [Fact]
    public async Task RejectionReachesTheClientWithItsReason()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider services = CreateClient(factory);
        OrderLevelSettings invalid = new([new(1, 1), new(3, 1), new(3, 2)]);

        ErrorMessage? error = await CreateLevels(services).SaveSettings(invalid);

        Assert.False(string.IsNullOrWhiteSpace(error?.Message));
        Assert.Equal((await factory.Services.GetRequiredService<IOrderLevelManager>().SaveSettings(invalid))?.Message, error?.Message);
        Assert.Equal(Default.Levels, (await factory.Services.GetRequiredService<IOrderLevelManager>().Settings.FirstAsync()).Levels);
    }

    [Theory]
    [InlineData("{}", HttpStatusCode.BadRequest)]
    [InlineData("""{"levels":null}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"levels":[{"minNeed":1,"missing":1},null]}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"levels":[{"minNeed":1,"missing":1.5}]}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"levels":[]}""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("""{"levels":[{"minNeed":1}]}""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("""{"levels":[{"minNeed":1,"missing":32767}]}""", HttpStatusCode.UnprocessableEntity)]
    public async Task UnusableRequestsAreRejected(string json, HttpStatusCode expected)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using StringContent content = new(json, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.PutAsync("/api/order-level-manager/settings", content, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<OrderLevelSettings> Next(StreamReader reader)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (await reader.ReadLineAsync(timeout.Token) != $"event: {SsEventNames.OrderLevelSettings}")
        {
        }

        string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        return JsonSerializer.Deserialize(data, (JsonTypeInfo<OrderLevelSettings>)options.GetTypeInfo(typeof(OrderLevelSettings)))!;
    }

    private static IOrderLevelManager CreateLevels(ServiceProvider client) => new OrderLevelManagerApi(null!, client.GetRequiredService<IOrderLevelManagerApi>());

    // Uses the real registration, so that the base path of the client is covered as well.
    private static ServiceProvider CreateClient(IsolatedHostFactory factory)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, factory.Server.BaseAddress.AbsoluteUri);
        Assert.Contains(services, service => service.ServiceType == typeof(IOrderLevelManager) && service.ImplementationType == typeof(OrderLevelManagerApi));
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
