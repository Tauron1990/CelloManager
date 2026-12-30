// ReSharper disable All
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager.Services.Data;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class SerializerContextTests
{
    [Fact]
    public void RoundTripsInventoryWithSpoolAmounts()
    {
        SpoolData[] inventory = [SpoolData.New("123", "Foil", 2, 5)];
        JsonTypeInfo<SpoolData[]> typeInfo = SerializerContext.Instance.SpoolDataArray;

        string json = JsonSerializer.Serialize(inventory, typeInfo);

        Assert.Equal(inventory, JsonSerializer.Deserialize(json, typeInfo));
    }

    [Fact]
    public void RoundTripsPendingOrderSpools()
    {
        SpoolData spool = SpoolData.New("123", "Foil", 2, 5);
        PendingOrder order = PendingOrder.New([spool], item => item.NeedAmount);
        JsonTypeInfo<ImmutableList<OrderedSpoolList>> typeInfo = SerializerContext.Instance.ImmutableListOrderedSpoolList;

        string json = JsonSerializer.Serialize(order.Spools, typeInfo);
        ImmutableList<OrderedSpoolList>? groups = JsonSerializer.Deserialize(json, typeInfo);

        Assert.NotNull(groups);
        Assert.Equal(spool.NeedAmount, Assert.Single(Assert.Single(groups).Spools).Amount);
    }
}