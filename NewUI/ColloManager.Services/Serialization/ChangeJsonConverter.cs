using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using DynamicData;
using DynamicData.Kernel;

namespace ColloManager.Services.Serialization;

public sealed class ChangeJsonConverter<TObject, TKey> : JsonConverter<Change<TObject, TKey>>
    where TObject : notnull
    where TKey : notnull
{
    #pragma warning disable MA0051
    // ReSharper disable once CognitiveComplexity
    public override Change<TObject, TKey> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        #pragma warning restore MA0051
    {
        string reasonName = GetPropertyName(options, "reason");
        string keyName = GetPropertyName(options, "key");
        string currentName = GetPropertyName(options, "current");
        string previousName = GetPropertyName(options, "previous");
        string currentIndexName = GetPropertyName(options, "currentIndex");
        string previousIndexName = GetPropertyName(options, "previousIndex");

        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("A DynamicData change must be a JSON object.");
        }

        bool hasReason = false;
        bool hasKey = false;
        bool hasCurrent = false;
        bool hasPrevious = false;
        bool hasCurrentIndex = false;
        bool hasPreviousIndex = false;
        ChangeReason reason = default;
        TKey? key = default;
        TObject? current = default;
        Optional<TObject> previous = Optional.None<TObject>();
        int currentIndex = default;
        int previousIndex = default;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                break;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException("A DynamicData change must contain property names.");
            }

            string propertyName = reader.GetString()!;
            if (!reader.Read())
            {
                throw new JsonException("Unexpected end of JSON while reading a DynamicData change.");
            }

            if (IsProperty(propertyName, reasonName, options))
            {
                EnsurePropertyNotRepeated(hasReason, propertyName);
                reason = JsonSerializer.Deserialize(ref reader, GetTypeInfo<ChangeReason>(options));
                hasReason = true;
            }
            else if (IsProperty(propertyName, keyName, options))
            {
                EnsurePropertyNotRepeated(hasKey, propertyName);
                key = DeserializeRequired<TKey>(ref reader, options, propertyName);
                hasKey = true;
            }
            else if (IsProperty(propertyName, currentName, options))
            {
                EnsurePropertyNotRepeated(hasCurrent, propertyName);
                current = DeserializeRequired<TObject>(ref reader, options, propertyName);
                hasCurrent = true;
            }
            else if (IsProperty(propertyName, previousName, options))
            {
                EnsurePropertyNotRepeated(hasPrevious, propertyName);
                if (reader.TokenType != JsonTokenType.Null)
                {
                    previous = Optional.Some(DeserializeRequired<TObject>(ref reader, options, propertyName));
                }

                hasPrevious = true;
            }
            else if (IsProperty(propertyName, currentIndexName, options))
            {
                EnsurePropertyNotRepeated(hasCurrentIndex, propertyName);
                currentIndex = JsonSerializer.Deserialize(ref reader, GetTypeInfo<int>(options));
                hasCurrentIndex = true;
            }
            else if (IsProperty(propertyName, previousIndexName, options))
            {
                EnsurePropertyNotRepeated(hasPreviousIndex, propertyName);
                previousIndex = JsonSerializer.Deserialize(ref reader, GetTypeInfo<int>(options));
                hasPreviousIndex = true;
            }
            else
            {
                reader.Skip();
            }
        }

        if (reader.TokenType != JsonTokenType.EndObject)
        {
            throw new JsonException("Unexpected end of JSON while reading a DynamicData change.");
        }

        if (!hasReason || !hasKey || !hasCurrent || !hasCurrentIndex || !hasPreviousIndex)
        {
            throw new JsonException("A DynamicData change is missing a required property.");
        }

        if (!Enum.IsDefined(reason))
        {
            throw new JsonException($"'{reason}' is not a valid DynamicData change reason.");
        }

        if (reason == ChangeReason.Moved && (currentIndex < 0 || previousIndex < 0))
        {
            throw new JsonException("Moved changes must have non-negative current and previous indices.");
        }

        try
        {
            return new Change<TObject, TKey>(reason, key!, current!, previous, currentIndex, previousIndex);
        }
        catch (ArgumentException exception)
        {
            throw new JsonException("The DynamicData change contains an invalid reason and previous value combination.", exception);
        }
    }

    public override void Write(Utf8JsonWriter writer, Change<TObject, TKey> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WritePropertyName(GetPropertyName(options, "reason"));
        JsonSerializer.Serialize(writer, value.Reason, GetTypeInfo<ChangeReason>(options));
        writer.WritePropertyName(GetPropertyName(options, "key"));
        JsonSerializer.Serialize(writer, value.Key, GetTypeInfo<TKey>(options));
        writer.WritePropertyName(GetPropertyName(options, "current"));
        JsonSerializer.Serialize(writer, value.Current, GetTypeInfo<TObject>(options));
        writer.WritePropertyName(GetPropertyName(options, "previous"));
        if (value.Previous.HasValue)
        {
            JsonSerializer.Serialize(writer, value.Previous.Value, GetTypeInfo<TObject>(options));
        }
        else
        {
            writer.WriteNullValue();
        }

        writer.WriteNumber(GetPropertyName(options, "currentIndex"), value.CurrentIndex);
        writer.WriteNumber(GetPropertyName(options, "previousIndex"), value.PreviousIndex);
        writer.WriteEndObject();
    }

    private static JsonTypeInfo<T> GetTypeInfo<T>(JsonSerializerOptions options)
        => (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));

    private static string GetPropertyName(JsonSerializerOptions options, string propertyName)
        => options.PropertyNamingPolicy?.ConvertName(propertyName) ?? propertyName;

    private static bool IsProperty(string actualName, string expectedName, JsonSerializerOptions options)
        => string.Equals(actualName, expectedName, options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    private static void EnsurePropertyNotRepeated(bool isRepeated, string propertyName)
    {
        if (isRepeated)
        {
            throw new JsonException($"The '{propertyName}' property is repeated.");
        }
    }

    private static T DeserializeRequired<T>(ref Utf8JsonReader reader, JsonSerializerOptions options, string propertyName)
        where T : notnull
    {
        T? value = JsonSerializer.Deserialize(ref reader, GetTypeInfo<T>(options));
        return value ?? throw new JsonException($"The '{propertyName}' property cannot be null.");
    }
}