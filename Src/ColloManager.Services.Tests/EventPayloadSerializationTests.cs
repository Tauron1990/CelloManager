// ReSharper disable All
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Serialization;
using DynamicData;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class EventPayloadSerializationTests
{
    private static readonly SpoolData Spool = SpoolData.New("123", "Foil", 2, 5);

    [Fact]
    public void RoundTripsAddedSpool()
    {
        Change<SpoolData, EntityId> actual = RoundTrip(new Change<SpoolData, EntityId>(ChangeReason.Add, Spool.Id, Spool));

        Assert.Equal(Spool, actual.Current);
        Assert.False(actual.Previous.HasValue);
    }

    [Fact]
    public void RoundTripsAddedCategory()
    {
        Change<SpoolCategory, SpoolCategory> actual = RoundTrip(
            new Change<SpoolCategory, SpoolCategory>(ChangeReason.Add, Spool.Category, Spool.Category));

        Assert.Equal(Spool.Category, actual.Current);
    }

    [Fact]
    public void RoundTripsAddedOrder()
    {
        PendingOrder order = PendingOrder.New([Spool], item => item.NeedAmount);

        Change<PendingOrder, EntityId> actual = RoundTrip(new Change<PendingOrder, EntityId>(ChangeReason.Add, order.Id, order));

        Assert.Equal(order.Id, actual.Current.Id);
        Assert.Equal(Spool.NeedAmount, Assert.Single(Assert.Single(actual.Current.Spools).Spools).Amount);
    }

    [Fact]
    public void RoundTripsSimpleValues()
    {
        Assert.Equal(Spool.Amount, RoundTripValue(Spool.Amount));
        Assert.Equal(SpoolPrice.From(1.5), RoundTripValue(SpoolPrice.From(1.5)));
        Assert.True(RoundTripValue(true));
    }

    private static Change<TData, TId> RoundTrip<TData, TId>(Change<TData, TId> change)
        where TData : notnull
        where TId : notnull
        => Assert.Single(RoundTripValue(new[] { change }));

    private static TValue RoundTripValue<TValue>(TValue value)
    {
        string json = JsonSerializer.Serialize(value, CreateServerOptions());
        var typeInfo = (JsonTypeInfo<TValue>)CreateClientOptions().GetTypeInfo(typeof(TValue));
        return JsonSerializer.Deserialize(json, typeInfo)!;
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