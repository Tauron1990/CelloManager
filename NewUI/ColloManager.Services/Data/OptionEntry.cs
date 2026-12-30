using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace ColloManager.Services.Data;

public sealed record OptionEntry(EntityId Id, string Value, string VerifyData) : IHasId
{
    private static readonly Guid OptionsNameSpace = new(0xC1DA20FC, 0x244F, 0x4A67, 0x92, 0xD5, 0xE1, 0x7, 0x18, 0xE2, 0xD4, 0x94) /* C1DA20FC-244F-4A67-92D5-E10718E2D494 */;

    public static EntityId CreateId(string name) => EntityId.Create(OptionsNameSpace, name);

    public static OptionEntry Serialize<TType>(string name, TType value, JsonTypeInfo<TType> typeInfo)
    {
        string verifyData = typeof(TType).FullName ?? string.Empty;
        string dataValue = JsonSerializer.Serialize(value, typeInfo);

        return new OptionEntry(CreateId(name), dataValue, verifyData);
    }

    public TType? Deserialize<TType>(JsonTypeInfo<TType> typeInfo)
    {
        string verifyData = typeof(TType).FullName ?? string.Empty;
        return !string.Equals(verifyData, VerifyData, StringComparison.Ordinal)
            ? throw new InvalidOperationException("Invalid data type")
            : JsonSerializer.Deserialize(Value.AsSpan(), typeInfo);
    }
}