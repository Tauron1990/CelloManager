// ReSharper disable All

using System.Net;
using System.Reactive.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Runs the registered client proxies for the history of the stock against the real endpoints and managers.</summary>
public sealed class StockHistoryApiTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);

    [Fact]
    public async Task BookingsOfTheClientAreRecordedAndCanBeQueried()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolData matt = await AddFoil(factory, "50", "Matt", 9);
        SpoolData gloss = await AddFoil(factory, "60", "Glanz", 3);
        await using ServiceProvider services = CreateClient(factory);
        ISpoolManager spools = new SpoolManagerApi(null!, services.GetRequiredService<ISpoolManagerApi>());
        IStockHistoryManager history = CreateHistory(services);

        await spools.RunDecrement(matt);
        await spools.RunReturn(matt);
        await spools.RunReturn(matt);
        Assert.True(await spools.CorrectStock([new(matt.Id, 5, 8), new(gloss.Id, 4, 3)]));
        Assert.False(await spools.CorrectStock([new(matt.Id, 5, 8), new(SpoolData.CreateId("70", "Matt"), 4, 3)]));

        StockMovementPage all = await history.GetMovements(new StockMovementQuery());
        Assert.Equal(
            [(4, StockMovementKind.Correction), (6, StockMovementKind.Correction), (9, StockMovementKind.Return), (8, StockMovementKind.Withdrawal)],
            all.Movements.Take(4).OrderByDescending(movement => movement.SpoolId == gloss.Id).ThenByDescending(movement => movement.Number).Select(movement => (movement.Stock, movement.Kind)));
        Assert.Equal(6, all.Movements.Count);
        Assert.False(all.HasOlder);

        StockMovementPage filtered = await history.GetMovements(new StockMovementQuery(matt.Id, StockMovementGroup.Consumption));
        Assert.Equal([StockMovementKind.Return, StockMovementKind.Withdrawal], filtered.Movements.Select(movement => movement.Kind));
        long withdrawal = filtered.Movements[^1].Number;
        Assert.Equal(2, (await history.GetMovements(new StockMovementQuery(Before: withdrawal))).Movements.Count);
        Assert.Equal(4, (await history.GetMovements(new StockMovementQuery(From: withdrawal))).Movements.Count);
    }

    [Fact]
    public async Task MovementsAndSettingsArriveInEveryBrowser()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        SpoolData foil = await AddFoil(factory, "50", "Matt", 9);
        await using ServiceProvider services = CreateClient(factory);
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));

        await CreateSpools(services).RunDecrement(foil);
        StockHistoryFoil received = await WaitFor<Change<StockHistoryFoil, EntityId>[], StockHistoryFoil>(
                                        reader, SsEventNames.StockHistoryFoils, changes => changes.Select(change => change.Current).FirstOrDefault(current => current.Consumption == 1));
        Assert.Equal((foil.Id, "50", "Matt", false), (received.Id, received.Name.Value, received.Category.Value, received.IsDeleted));

        Assert.Null(await CreateHistory(services).SaveSettings(new UndoSettings(17)));
        await WaitFor<UndoSettings, UndoSettings>(reader, SsEventNames.UndoSettings, settings => settings.Minutes == 17 ? settings : null);
    }

    [Fact]
    public async Task RejectedTimeReachesTheClientWithItsReason()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        await using ServiceProvider services = CreateClient(factory);

        ErrorMessage? error = await CreateHistory(services).SaveSettings(new UndoSettings(61));

        Assert.False(string.IsNullOrWhiteSpace(error?.Message));
        Assert.Equal(new UndoSettings(5), await factory.Services.GetRequiredService<IStockHistoryManager>().Settings.FirstAsync());
    }

    [Theory]
    [InlineData("PUT", "stock-history-manager/settings", "{}", HttpStatusCode.BadRequest)]
    [InlineData("PUT", "stock-history-manager/settings", """{"minutes":1.5}""", HttpStatusCode.BadRequest)]
    [InlineData("PUT", "stock-history-manager/settings", """{"minutes":-1}""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("GET", "stock-history-manager/movements?group=9", null, HttpStatusCode.BadRequest)]
    [InlineData("GET", "stock-history-manager/movements?foil=x", null, HttpStatusCode.BadRequest)]
    [InlineData("GET", "stock-history-manager/movements?before=x", null, HttpStatusCode.BadRequest)]
    [InlineData("GET", "stock-history-manager/movements", null, HttpStatusCode.OK)]
    [InlineData("POST", "spool-manager/correct", "[]", HttpStatusCode.BadRequest)]
    [InlineData("POST", "spool-manager/correct", "[null]", HttpStatusCode.BadRequest)]
    [InlineData("POST", "spool-manager/correct", """[{"id":"11111111-1111-1111-1111-111111111111","counted":-5,"shown":3}]""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "spool-manager/correct", """[{"id":"11111111-1111-1111-1111-111111111111","counted":5}]""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "spool-manager/correct", """[{"id":"11111111-1111-1111-1111-111111111111","counted":5,"shown":-1}]""", HttpStatusCode.BadRequest)]
    public async Task UnusableRequestsAreRejected(string method, string path, string? json, HttpStatusCode expected)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        factory.Services.GetRequiredService<SpoolRepository>();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(new HttpMethod(method), $"/api/{path}");
        if(json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<SpoolData> AddFoil(IsolatedHostFactory factory, string name, string category, int amount)
    {
        SpoolData foil = SpoolData.New(name, category, amount, 5);
        await factory.Services.GetRequiredService<SpoolRepository>().UpdateSpool(foil);
        return foil;
    }

    private static async Task<TResult> WaitFor<TEvent, TResult>(StreamReader reader, string name, Func<TEvent, TResult?> find) where TResult : class
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        while (true)
        {
            while (await reader.ReadLineAsync(timeout.Token) != $"event: {name}")
            {
            }

            string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
            if(find(JsonSerializer.Deserialize(data, (JsonTypeInfo<TEvent>)options.GetTypeInfo(typeof(TEvent)))!) is { } found)
            {
                return found;
            }
        }
    }

    private static ISpoolManager CreateSpools(ServiceProvider client) => new SpoolManagerApi(null!, client.GetRequiredService<ISpoolManagerApi>());

    private static IStockHistoryManager CreateHistory(ServiceProvider client) => new StockHistoryManagerApi(null!, client.GetRequiredService<IStockHistoryManagerApi>());

    // Uses the real registration, so that the base path of the client is covered as well.
    private static ServiceProvider CreateClient(IsolatedHostFactory factory)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.Configure<JsonSerializerOptions>(ConfigureClientOptions);
        ClientCoreConfig.Config(services, factory.Server.BaseAddress.AbsoluteUri);
        Assert.Contains(services, service => service.ServiceType == typeof(IStockHistoryManager) && service.ImplementationType == typeof(StockHistoryManagerApi));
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

    private static IsolatedHostFactory CreateFactory()
    {
        ISpoolManager proxy = DispatchProxy.Create<ISpoolManager, RealSpoolManager>();
        IsolatedHostFactory factory = new(proxy);
        ((RealSpoolManager)(object)proxy).Target = new Lazy<ISpoolManager>(() => ActivatorUtilities.CreateInstance<SpoolManager>(factory.Services));
        return factory;
    }

    /// <summary>The isolated host needs a spool manager before its services exist; this one forwards to the real implementation.</summary>
    private class RealSpoolManager : DispatchProxy
    {
        public Lazy<ISpoolManager> Target { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod!.Invoke(Target.Value, args);
    }
}
