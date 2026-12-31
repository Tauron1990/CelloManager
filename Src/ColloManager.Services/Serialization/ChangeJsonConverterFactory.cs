using System.Text.Json;
using System.Text.Json.Serialization;
using DynamicData;

namespace ColloManager.Services.Serialization;

public sealed class ChangeJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
        => typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Change<,>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type[] typeArguments = typeToConvert.GetGenericArguments();
        Type converterType = typeof(ChangeJsonConverter<,>).MakeGenericType(typeArguments);
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }
}