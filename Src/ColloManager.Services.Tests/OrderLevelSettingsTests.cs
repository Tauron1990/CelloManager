// ReSharper disable All

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class OrderLevelSettingsTests
{
    [Fact]
    public void DefaultLevelsAreThoseOfTheFormerRule()
        => Assert.Equal([new OrderLevel(1, 1), new OrderLevel(3, 2), new OrderLevel(7, 3), new OrderLevel(10, 5)], OrderLevelSettings.Default.Levels);

    [Fact]
    public void DefaultLevelsDecideLikeTheFormerRule()
    {
        for (int need = 0; need <= 12; need++)
        {
            for (int available = 0; available <= need + 1; available++)
            {
                Assert.True(
                    FormerRule(need, available) == OrderLevelSettings.Default.ShouldOrder(need, available),
                    $"Different decision for need {need} and stock {available}");
            }
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public void NothingIsOrderedWithoutANeed(int need, int available) => Assert.False(Create((1, 1)).ShouldOrder(need, available));

    [Theory]
    [InlineData(4, 2, true)]
    [InlineData(4, 3, false)]
    [InlineData(5, 2, false)]
    [InlineData(5, 1, true)]
    [InlineData(19, 15, true)]
    [InlineData(19, 16, false)]
    [InlineData(20, 19, true)]
    [InlineData(32766, 32765, true)]
    [InlineData(32766, 32766, false)]
    public void HighestReachedLevelDecidesInAnyOrder(int need, int available, bool expected)
    {
        Assert.Equal(expected, Create((1, 2), (5, 4), (20, 1)).ShouldOrder(need, available));
        Assert.Equal(expected, Create((20, 1), (1, 2), (5, 4)).ShouldOrder(need, available));
    }

    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(1, 1, false)]
    [InlineData(4, 0, true)]
    [InlineData(4, 1, false)]
    [InlineData(5, 0, true)]
    [InlineData(5, 1, false)]
    [InlineData(6, 1, true)]
    [InlineData(6, 2, false)]
    public void LevelAboveTheNeedOrdersWhenNothingIsLeft(int need, int available, bool expected)
        => Assert.Equal(expected, Create((1, 5)).ShouldOrder(need, available));

    [Fact]
    public void ValidLevelsHaveNoProblem()
    {
        Assert.Null(OrderLevelSettings.Default.FindProblem());
        Assert.Null(Create((1, 32766)).FindProblem());
        Assert.Null(Create((32766, 1), (1, 1)).FindProblem());
        Assert.Null(Create([.. Enumerable.Range(1, 20).Select(number => (number, 1))]).FindProblem());
    }

    public static TheoryData<OrderLevelSettings> InvalidLevels =>
    [
        new OrderLevelSettings(null!),
        new OrderLevelSettings([new OrderLevel(1, 1), null!]),
        Create(),
        Create((2, 1)),
        Create((1, 0)),
        Create((1, -1)),
        Create((1, 32767)),
        Create((1, 1), (0, 1)),
        Create((1, 1), (-5, 1)),
        Create((1, 1), (32767, 1)),
        Create((1, 1), (1, 2)),
        Create((1, 1), (3, 1), (3, 2)),
        Create([.. Enumerable.Range(1, 21).Select(number => (number, 1))]),
    ];

    [Theory]
    [MemberData(nameof(InvalidLevels), DisableDiscoveryEnumeration = true)]
    public void InvalidLevelsAreExplained(OrderLevelSettings settings) => Assert.False(string.IsNullOrWhiteSpace(settings.FindProblem()));

    [Fact]
    public void LevelsAreComparedByTheirContent()
    {
        OrderLevelSettings first = Create((1, 1), (3, 2));

        Assert.Equal(first, Create((1, 1), (3, 2)));
        Assert.Equal(first.GetHashCode(), Create((1, 1), (3, 2)).GetHashCode());
        Assert.NotEqual(first, Create((1, 1), (3, 3)));
        Assert.NotEqual(first, Create((1, 1)));
        Assert.NotEqual(first, Create((3, 2), (1, 1)));
    }

    [Fact]
    public void RoundTripsTheLevels()
    {
        OrderLevelSettings settings = Create((1, 2), (32766, 32766));

        string json = JsonSerializer.Serialize(settings, CreateServerOptions());
        OrderLevelSettings? read = JsonSerializer.Deserialize(json, (JsonTypeInfo<OrderLevelSettings>)CreateClientOptions().GetTypeInfo(typeof(OrderLevelSettings)));

        Assert.Equal(settings.Levels, read?.Levels);
    }

    private static OrderLevelSettings Create(params (int MinNeed, int Missing)[] levels)
        => new([.. levels.Select(level => new OrderLevel(level.MinNeed, level.Missing))]);

    // The fixed rule before the levels became adjustable.
    private static bool FormerRule(int need, int available)
        => need switch
        {
            0 => false,
            >= 10 => need - 4 > available,
            >= 7 => need - 2 > available,
            >= 3 => need - 1 > available,
            _ => available < need,
        };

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
