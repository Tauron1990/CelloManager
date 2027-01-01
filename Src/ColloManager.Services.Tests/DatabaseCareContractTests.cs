// ReSharper disable All

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Serialization;
using ColloManager_Services;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class DatabaseCareContractTests
{
    [Theory]
    [InlineData(0, "0 kB")]
    [InlineData(20_480, "20 kB")]
    [InlineData(49_999, "50 kB")]
    [InlineData(50_000, "0,1 MB")]
    [InlineData(900_000, "0,9 MB")]
    [InlineData(4_200_000, "4,2 MB")]
    [InlineData(1_234_567_890, "1234,6 MB")]
    public void SizeIsShortAndNeverRoundedToNothing(long bytes, string expected)
    {
        System.Globalization.CultureInfo previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        try
        {
            Assert.Equal(expected, DataSize.Format(bytes));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void StatusReachesTheClientUnchanged()
    {
        DatabaseCareStatus status = new(
            new DatabaseUsage(4_200_000, 900_000),
            true,
            true,
            new CompactionResult(EntityId.CreateNew(), 900_000, [new CompactionFailure("tasks.db", "Grund")]));

        DatabaseCareStatus actual = RoundTrip(status);

        Assert.Equal((status.Usage, true, true), (actual.Usage, actual.IsUnreadable, actual.IsCompacting));
        Assert.Equal((status.LastCompaction!.RunId, 900_000), (actual.LastCompaction!.RunId, actual.LastCompaction.Gain));
        Assert.Equal(status.LastCompaction.Failures, actual.LastCompaction.Failures);
        Assert.Equal(new DatabaseCareStatus(), RoundTrip(new DatabaseCareStatus()));
    }

    private static DatabaseCareStatus RoundTrip(DatabaseCareStatus status)
    {
        // The options of the host, then those of the WebAssembly client.
        JsonSerializerOptions server = new(JsonSerializerDefaults.Web)
                                       {
                                           TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance, new DefaultJsonTypeInfoResolver()),
                                           Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
                                       };
        JsonSerializerOptions client = new()
                                       {
                                           PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                                           TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
                                           Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
                                       };
        return JsonSerializer.Deserialize(JsonSerializer.Serialize(status, server), (JsonTypeInfo<DatabaseCareStatus>)client.GetTypeInfo(typeof(DatabaseCareStatus)))!;
    }
}
