using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ColloManager.Services.Serialization;
using DynamicData;
using DynamicData.Kernel;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class ChangeJsonConverterTests
{
    [Theory]
    [InlineData(ChangeReason.Add)]
    [InlineData(ChangeReason.Update)]
    [InlineData(ChangeReason.Remove)]
    [InlineData(ChangeReason.Refresh)]
    [InlineData(ChangeReason.Moved)]
    public void RoundTripsEachChangeReason(ChangeReason reason)
    {
        Change<string, int> expected = CreateChange(reason);
        JsonSerializerOptions options = CreateOptions();

        string json = JsonSerializer.Serialize(expected, options);
        Change<string, int> actual = JsonSerializer.Deserialize<Change<string, int>>(json, options);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void UsesNestedConvertersForValueAndPrevious()
    {
        Change<ChangeTestPayload, string> expected = new(
            ChangeReason.Update,
            "key",
            new ChangeTestPayload("current-value"),
            Optional.Some(new ChangeTestPayload("previous-value")),
            3,
            2);
        JsonSerializerOptions options = CreateOptions();
        options.Converters.Add(new PayloadJsonConverter());

        string json = JsonSerializer.Serialize(expected, options);
        Change<ChangeTestPayload, string> actual = JsonSerializer.Deserialize<Change<ChangeTestPayload, string>>(json, options);

        Assert.Equal(expected, actual);
        Assert.Contains("\"current\":\"current-value\"", json);
        Assert.Contains("\"previous\":\"previous-value\"", json);
    }

    [Fact]
    public void SupportsDirectClosedConverterRegistrationWithValueTypes()
    {
        Change<int, string> expected = new(ChangeReason.Update, "key", 12, Optional.Some(8), 4, 2);
        JsonSerializerOptions options = new();
        options.Converters.Add(new ChangeJsonConverter<int, string>());

        string json = JsonSerializer.Serialize(expected, options);
        Change<int, string> actual = JsonSerializer.Deserialize<Change<int, string>>(json, options);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void HonorsNamingPolicyAndCaseInsensitivePropertyMatching()
    {
        JsonSerializerOptions options = CreateOptions();
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;
        Change<string, int> value = CreateChange(ChangeReason.Update);

        string serialized = JsonSerializer.Serialize(value, options);
        Change<string, int> deserialized = JsonSerializer.Deserialize<Change<string, int>>(
            """{"REASON":1,"KEY":10,"CURRENT":"current","PREVIOUS":"previous","CURRENTINDEX":3,"PREVIOUSINDEX":2}""",
            options);

        Assert.Contains("\"currentIndex\"", serialized);
        Assert.Equal(value, deserialized);
    }

    [Fact]
    public void IgnoresUnknownProperties()
    {
        JsonSerializerOptions options = CreateOptions();
        Change<string, int> change = JsonSerializer.Deserialize<Change<string, int>>(
            """{"reason":0,"key":10,"current":"current","previous":null,"currentIndex":-1,"previousIndex":-1,"unknown":{"value":true}}""",
            options);

        Assert.Equal(CreateChange(ChangeReason.Add), change);
    }

    [Fact]
    public void WorksWithSourceGeneratedMetadata()
    {
        JsonSerializerOptions options = CreateOptions();
        options.Converters.Add(new PayloadJsonConverter());
        ChangeTestJsonContext context = new(options);
        JsonTypeInfo<Change<ChangeTestPayload, int>> typeInfo = (JsonTypeInfo<Change<ChangeTestPayload, int>>)context.GetTypeInfo(typeof(Change<ChangeTestPayload, int>))!;
        Change<ChangeTestPayload, int> expected = new(
            ChangeReason.Add,
            8,
            new ChangeTestPayload("current"),
            Optional.None<ChangeTestPayload>(),
            -1,
            -1);

        string json = JsonSerializer.Serialize(expected, typeInfo);
        Change<ChangeTestPayload, int> actual = JsonSerializer.Deserialize(json, typeInfo);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"reason":99,"key":1,"current":"current","previous":null,"currentIndex":-1,"previousIndex":-1}""")]
    [InlineData("""{"reason":0,"key":1,"current":"current","previous":"old","currentIndex":-1,"previousIndex":-1}""")]
    [InlineData("""{"reason":1,"key":1,"current":"current","previous":null,"currentIndex":-1,"previousIndex":-1}""")]
    [InlineData("""{"reason":4,"key":1,"current":"current","previous":null,"currentIndex":-1,"previousIndex":0}""")]
    [InlineData("""{"reason":0,"key":1,"previous":null,"currentIndex":-1,"previousIndex":-1}""")]
    [InlineData("""{"reason":0,"key":1,"current":null,"previous":null,"currentIndex":-1,"previousIndex":-1}""")]
    public void RejectsMalformedChanges(string json)
    {
        JsonSerializerOptions options = CreateOptions();

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Change<string, int>>(json, options));
    }

    private static Change<string, int> CreateChange(ChangeReason reason)
        => reason switch
        {
            ChangeReason.Add => new(reason, 10, "current", Optional.None<string>(), -1, -1),
            ChangeReason.Update => new(reason, 10, "current", Optional.Some("previous"), 3, 2),
            ChangeReason.Remove => new(reason, 10, "current", Optional.None<string>(), -8, 9),
            ChangeReason.Refresh => new(reason, 10, "current", Optional.None<string>(), -4, -2),
            ChangeReason.Moved => new(reason, 10, "current", Optional.None<string>(), 3, 2),
            _ => throw new ArgumentOutOfRangeException(nameof(reason)),
        };

    private static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions options = new();
        options.Converters.Add(new ChangeJsonConverterFactory());
        return options;
    }

    private sealed class PayloadJsonConverter : JsonConverter<ChangeTestPayload>
    {
        public override ChangeTestPayload Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new(reader.GetString() ?? throw new JsonException("A payload cannot be null."));

        public override void Write(Utf8JsonWriter writer, ChangeTestPayload value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }
}

internal sealed record ChangeTestPayload(string Value);

[JsonSerializable(typeof(Change<ChangeTestPayload, int>))]
internal sealed partial class ChangeTestJsonContext : JsonSerializerContext
{
}
