// ReSharper disable All
using System.Collections.Immutable;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

/// <summary>The client knows only the registered types, so both directions must work with its options.</summary>
public sealed class CustomOrderSerializationTests
{
    private static readonly ImmutableList<OrderPosition> Positions = [new("50,5 x", "Matt", 3), new("100", "Glänzend", 32766)];

    [Fact]
    public void RoundTripsTheRequestOfTheClient()
        => Assert.Equal(Positions, RoundTrip(new PlaceCustomOrderRequest(Positions), CreateClientOptions(), CreateServerOptions()).Positions);

    [Fact]
    public void RoundTripsTheMissingPositionsOfTheServer()
        => Assert.Equal(Positions, RoundTrip(Positions, CreateServerOptions(), CreateClientOptions()));

    private static TValue RoundTrip<TValue>(TValue value, JsonSerializerOptions sender, JsonSerializerOptions receiver)
    {
        string json = JsonSerializer.Serialize(value, (JsonTypeInfo<TValue>)sender.GetTypeInfo(typeof(TValue)));
        return JsonSerializer.Deserialize(json, (JsonTypeInfo<TValue>)receiver.GetTypeInfo(typeof(TValue)))!;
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
