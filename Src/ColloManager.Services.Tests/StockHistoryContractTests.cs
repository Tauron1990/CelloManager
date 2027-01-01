// ReSharper disable All

using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Serialization;
using DynamicData;
using Xunit;

namespace ColloManager.Services.Tests;

/// <summary>Rules and JSON that server and client share for the history of the stock.</summary>
public sealed class StockHistoryContractTests
{
    private static readonly EntityId Foil = SpoolData.CreateId("50", "Matt");

    // The numbers are stored in the database and must never change.
    [Theory]
    [InlineData(StockMovementKind.Withdrawal, 1, StockMovementGroup.Consumption)]
    [InlineData(StockMovementKind.Receipt, 2, StockMovementGroup.Receipts)]
    [InlineData(StockMovementKind.ReversedWithdrawal, 3, StockMovementGroup.Consumption)]
    [InlineData(StockMovementKind.ReversedReceipt, 4, StockMovementGroup.Receipts)]
    [InlineData(StockMovementKind.Return, 5, StockMovementGroup.Consumption)]
    [InlineData(StockMovementKind.Delivery, 6, StockMovementGroup.Receipts)]
    [InlineData(StockMovementKind.Correction, 7, StockMovementGroup.Corrections)]
    [InlineData(StockMovementKind.Import, 8, StockMovementGroup.Corrections)]
    [InlineData(StockMovementKind.InitialStock, 9, StockMovementGroup.Corrections)]
    [InlineData(StockMovementKind.Deletion, 10, StockMovementGroup.Corrections)]
    public void EveryKindHasAStoredNumberAndAGroup(StockMovementKind kind, int number, StockMovementGroup group)
    {
        Assert.Equal(number, (int)kind);
        Assert.Equal(group, kind.GetGroup());
        Assert.Contains(kind, StockMovementKinds.GetKinds(group));
        Assert.Equal(10, Enum.GetValues<StockMovementKind>().Length);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public void UndoTimeIsLimited(int minutes, bool isValid) => Assert.Equal(isValid, new UndoSettings(minutes).FindProblem() is null);

    [Theory]
    [InlineData(8, 5, 8, 5)]
    [InlineData(7, 5, 8, 4)]
    [InlineData(1, 0, 8, 0)]
    [InlineData(32766, 9, 8, 32766)]
    public void CorrectionAppliesTheDifferenceWithinTheLimits(int current, int counted, int shown, int expected)
        => Assert.Equal(expected, StockCorrection.Apply(current, counted, shown));

    // Amounts outside the limits cannot even be created, apart from the value for a missing amount.
    [Fact]
    public void CorrectionNeedsACountedAmount()
    {
        Assert.True(StockCorrection.AreValid([new StockCorrection(Foil, 0, 32766)]));
        Assert.False(StockCorrection.AreValid([new StockCorrection(Foil, SpoolAmount.NotSet, 3)]));
    }

    // Otherwise the difference would book one spool more than counted.
    [Fact]
    public void CorrectionNeedsAShownAmount()
        => Assert.False(StockCorrection.AreValid([new StockCorrection(Foil, 3, SpoolAmount.NotSet)]));

    [Fact]
    public void EveryFoilIsCorrectedAtMostOnce()
    {
        Assert.False(StockCorrection.AreValid([]));
        Assert.False(StockCorrection.AreValid([new(Foil, 1, 2), new(Foil, 1, 2)]));
        Assert.True(StockCorrection.AreValid([new(Foil, 1, 2), new(SpoolData.CreateId("50", "Glanz"), 1, 2)]));
    }

    [Fact]
    public void ContractsSurviveTheWayBetweenServerAndClient()
    {
        StockMovement movement = new(7, new DateTimeOffset(2026, 12, 31, 23, 59, 58, TimeSpan.Zero), Foil, "50", "Matt", StockMovementKind.Withdrawal, -1, 4);
        StockMovementPage page = RoundTrip(new StockMovementPage([movement], true));
        Assert.Equal(movement, Assert.Single(page.Movements));
        Assert.True(page.HasOlder);

        Assert.Equal(new UndoSettings(0), RoundTrip(new UndoSettings(0)));
        Assert.Equal([new StockCorrection(Foil, 0, 32766)], RoundTrip<ImmutableList<StockCorrection>>([new StockCorrection(Foil, 0, 32766)]));

        StockHistoryFoil foil = new(Foil, "50", "Matt", true, 3, 7);
        Change<StockHistoryFoil, EntityId> change = Assert.Single(RoundTrip<Change<StockHistoryFoil, EntityId>[]>([new(ChangeReason.Add, Foil, foil)]));
        Assert.Equal((ChangeReason.Add, Foil, foil), (change.Reason, change.Key, change.Current));
    }

    [Fact]
    public void UndoTimeIsRequired()
        => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{}", (JsonTypeInfo<UndoSettings>)CreateClientOptions().GetTypeInfo(typeof(UndoSettings))));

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
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };
}
