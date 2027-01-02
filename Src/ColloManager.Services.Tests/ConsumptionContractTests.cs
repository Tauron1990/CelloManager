// ReSharper disable All

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

/// <summary>The calculation of the consumption, the rules for the surcharge and the way of both between client and server.</summary>
public sealed class ConsumptionContractTests
{
    private const string OutOfRange = "Der Wert muss zwischen 0 und 100 liegen.";
    private const string TooPrecise = "Es ist höchstens eine Nachkommastelle erlaubt.";

    private static readonly JobPart Part = new(EntityId.CreateNew(), null, SpoolName.From("50"), SpoolCategory.From("Matt"), 1, 70, 100, 2500);

    [Theory]
    [InlineData("100", 2500, 1, "0", "2500")]
    [InlineData("100", 2500, 1, "5", "2625")]
    [InlineData("70", 5000, 2, "0", "7000")]
    [InlineData("33.3", 7, 1, "0", "2.331")]
    [InlineData("33.3", 7, 2, "2.5", "4.77855")]
    [InlineData("1", 1, 1, "0.1", "0.01001")]
    [InlineData("200", 1_000_000, 2, "100", "8000000")]
    public void MetersFollowFromLengthSheetsSidesAndSurcharge(string length, int sheets, int sides, string waste, string expected)
    {
        JobPart part = Part with { Length = Number(length), Sheets = sheets, Sides = sides };

        JobConsumption consumption = JobConsumption.Calculate(part, new ConsumptionSettings(Number(waste)), RollLengthList.Empty);

        Assert.Equal(Number(expected), consumption.Meters);
        Assert.Null(consumption.Rolls);
        Assert.Equal(consumption, JobConsumption.Calculate(part with { Width = 20 }, new ConsumptionSettings(Number(waste)), RollLengthList.Empty));
    }

    [Theory]
    [InlineData("100", 8400, "0", "2.8")]
    [InlineData("100", 3000, "5", "1.05")]
    [InlineData("0.3", 1, "0", "0.000001")]
    public void RollsFollowFromTheUnroundedMeters(string length, int sheets, string waste, string expected)
    {
        JobPart part = Part with { Length = Number(length), Sheets = sheets };

        JobConsumption consumption = JobConsumption.Calculate(part, new ConsumptionSettings(Number(waste)), Lengths(("Glanz", 1), ("Matt", 3000)));

        Assert.Equal(Number(expected), consumption.Rolls);
    }

    [Fact]
    public void OnlyTheCategoryOfTheFoilCounts()
    {
        Assert.Null(JobConsumption.Calculate(Part, ConsumptionSettings.Default, Lengths(("Glanz", 3000))).Rolls);
        Assert.Equal(1, JobConsumption.Calculate(Part with { FoilName = SpoolName.From("70") }, ConsumptionSettings.Default, Lengths(("Matt", 2500))).Rolls);
    }

    [Fact]
    public void ListContainsOnlyValidLengthsInAStableOrder()
    {
        PriceDefinition matt = PriceDefinition.New("Matt", 0, 2999.5);
        PriceDefinition glanz = PriceDefinition.New("Glanz", 3.5, 32766);
        PriceDefinition unset = PriceDefinition.New("Ohne", 3.5, SpoolLenght.NotSet);

        RollLengthList list = RollLengthList.Create([matt, unset, glanz]);

        Assert.Equal([new RollLength(SpoolCategory.From("Glanz"), 32766), new RollLength(SpoolCategory.From("Matt"), 2999.5m)], list.Entries);
        Assert.Equal(2999.5m, list.Find(SpoolCategory.From("Matt")));
        Assert.Null(list.Find(SpoolCategory.From("Ohne")));
        Assert.Empty(RollLengthList.Create([]).Entries);
    }

    /// <summary>The smallest numbers that the price editor accepts must neither divide by zero nor leave the range of the result.</summary>
    [Theory]
    [InlineData(double.Epsilon)]
    [InlineData(1e-28)]
    [InlineData(1e-20)]
    [InlineData(0.001)]
    public void TinyLengthDoesNotBreakTheCalculation(double length)
    {
        JobPart part = Part with { Length = 200, Sheets = 1_000_000, Sides = 2 };
        RollLengthList list = RollLengthList.Create([PriceDefinition.New("Matt", 1, length)]);

        Assert.Equal(8_000_000, JobConsumption.Calculate(part, new ConsumptionSettings(100), list).Meters);
    }

    /// <summary>Otherwise every changed price would be sent to all browsers as a change of the lengths.</summary>
    [Fact]
    public void EqualityDependsOnTheEntries()
    {
        RollLengthList list = Lengths(("Glanz", 1000), ("Matt", 3000));
        RollLengthList same = Lengths(("Glanz", 1000), ("Matt", 3000));

        Assert.Equal(list, same);
        Assert.Equal(list.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(list, Lengths(("Glanz", 1000), ("Matt", 2000)));
        Assert.NotEqual(list, Lengths(("Glanz", 1000)));
    }

    [Theory]
    [InlineData("0", null)]
    [InlineData("0.1", null)]
    [InlineData("5.00", null)]
    [InlineData("100", null)]
    [InlineData("-0.1", OutOfRange)]
    [InlineData("100.1", OutOfRange)]
    [InlineData("99.95", TooPrecise)]
    [InlineData("0.05", TooPrecise)]
    public void SurchargeHasLimits(string waste, string? expected) => Assert.Equal(expected, new ConsumptionSettings(Number(waste)).FindProblem());

    [Fact]
    public void NothingIsAddedByDefault() => Assert.Equal(0, ConsumptionSettings.Default.WastePercent);

    [Fact]
    public void BothSurviveTheWayToTheClient()
    {
        RollLengthList list = Lengths(("Glanz", 1000), ("Matt", 2999.5m));

        Assert.Equal(list.Entries, Deserialize<RollLengthList>(Serialize(list)).Entries);
        Assert.Empty(Deserialize<RollLengthList>(Serialize(RollLengthList.Empty)).Entries);
        Assert.Equal(new ConsumptionSettings(2.5m), Deserialize<ConsumptionSettings>(Serialize(new ConsumptionSettings(2.5m))));
        Assert.Throws<JsonException>(() => Deserialize<ConsumptionSettings>("{}"));
    }

    private static decimal Number(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    private static RollLengthList Lengths(params (string Category, decimal Meters)[] entries)
        => new([.. entries.Select(entry => new RollLength(SpoolCategory.From(entry.Category), entry.Meters))]);

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, (JsonTypeInfo<T>)CreateOptions().GetTypeInfo(typeof(T)));

    private static T Deserialize<T>(string json) => JsonSerializer.Deserialize(json, (JsonTypeInfo<T>)CreateOptions().GetTypeInfo(typeof(T)))!;

    // Mirrors the options of client and server.
    private static JsonSerializerOptions CreateOptions()
        => new()
           {
               PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };
}
