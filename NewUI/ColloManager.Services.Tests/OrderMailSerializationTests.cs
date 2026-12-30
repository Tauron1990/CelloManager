// ReSharper disable All

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class OrderMailSerializationTests
{
    [Fact]
    public void RoundTripsTheSettings()
    {
        OrderMailSettings settings = new("a@example.com", "Größe & Menge", "Hallo,", "Zeile 1\n{{ anrede }}", true);

        Assert.Equal(settings, RoundTrip(settings));
        Assert.Equal(OrderMailSettings.Default, RoundTrip(OrderMailSettings.Default));
    }

    [Fact]
    public void RoundTripsTheMail()
    {
        OrderMail mail = new("a@example.com", "Folien", "Grüße\n50: 3", "mailto:a@example.com?subject=Folien", false);

        Assert.Equal(mail, RoundTrip(mail));
    }

    [Fact]
    public void RoundTripsThePlacedOrder()
    {
        PendingOrder order = PendingOrder.New([SpoolData.New("50", "Matt", 0, 5)], spool => spool.NeedAmount);

        Assert.Equal(order.Id, RoundTrip(order).Id);
    }

    private static TValue RoundTrip<TValue>(TValue value)
    {
        string json = JsonSerializer.Serialize(value, CreateServerOptions());
        return JsonSerializer.Deserialize(json, (JsonTypeInfo<TValue>)CreateClientOptions().GetTypeInfo(typeof(TValue)))!;
    }

    // Mirrors ConfigureHttpJsonOptions in the ASP.NET Core host.
    private static JsonSerializerOptions CreateServerOptions()
        => new(JsonSerializerDefaults.Web)
           {
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance, new DefaultJsonTypeInfoResolver()),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };

    // Mirrors the options configured in the WebAssembly client.
    private static JsonSerializerOptions CreateClientOptions()
        => new()
           {
               PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
               Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };
}
