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

/// <summary>Runs the registered client proxies against the real endpoints.</summary>
public sealed class OrderMailApiTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);
    private static readonly OrderMailSettings Changed = new("a@example.com", "Bestellung", "Hallo", "{{ anrede }} {{ gesamt }}", true);
    private static readonly SpoolData Spool = SpoolData.New("50", "Matt", 0, 5);

    [Fact]
    public async Task PlacedOrderIsReturnedAndHasAMail()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        ServiceProvider client = CreateClient(factory);
        await factory.Services.GetRequiredService<SpoolRepository>().UpdateSpool(Spool);
        IOrderManager orders = new OrderManagerApi(null!, client.GetRequiredService<IOrderManagerApi>());
        IOrderMailManager mails = CreateMails(client);
        Assert.Null(await mails.SaveSettings(Changed));

        PendingOrder order = Assert.IsType<PendingOrder>((await orders.PlaceOrder()).Value);
        OrderMail mail = Assert.IsType<OrderMail>((await mails.CreateMail(order.Id)).Value);

        Assert.Equal("Hallo 5", mail.Body);
        Assert.Equal("mailto:a@example.com?subject=Bestellung&body=Hallo%205", mail.Link);
        Assert.IsNotType<PendingOrder>((await orders.PlaceOrder()).Value);
    }

    [Fact]
    public async Task RejectionReachesTheClientWithItsReason()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        IOrderMailManager mails = CreateMails(CreateClient(factory));

        ErrorMessage? template = await mails.SaveSettings(Changed with { Template = "{{ unbekannt }}" });
        ErrorMessage missing = Assert.IsType<ErrorMessage>((await mails.CreateMail(EntityId.CreateNew())).Value);

        Assert.Contains("unbekannt", template?.Message, StringComparison.Ordinal);
        Assert.Contains("nicht mehr offen", missing.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"recipient":null,"subject":"x","salutation":"","template":"x","openOnOrder":false}""")]
    [InlineData("""{"recipient":"","subject":"x","salutation":"","openOnOrder":false}""")]
    public async Task IncompleteSettingsAreABadRequest(string json)
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using StringContent content = new(json, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.PostAsync("/api/order-mail-manager/settings", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SettingsArriveInEveryBrowser()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                         .WaitAsync(Limit, TestContext.Current.CancellationToken);
        using StreamReader reader = new(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));

        Assert.Equal(OrderMailSettings.Default, await Next(reader));
        Assert.Null(await CreateMails(CreateClient(factory)).SaveSettings(Changed));
        Assert.Equal(Changed, await Next(reader));
    }

    private static async Task<OrderMailSettings> Next(StreamReader reader)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (await reader.ReadLineAsync(timeout.Token) != $"event: {SsEventNames.OrderMailSettings}")
        {
        }

        string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
        JsonSerializerOptions options = new();
        ConfigureClientOptions(options);
        return JsonSerializer.Deserialize(data, (JsonTypeInfo<OrderMailSettings>)options.GetTypeInfo(typeof(OrderMailSettings)))!;
    }

    private static IOrderMailManager CreateMails(ServiceProvider client) => new OrderMailManagerApi(null!, client.GetRequiredService<IOrderMailManagerApi>());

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
