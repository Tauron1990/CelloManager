using System;
using System.Globalization;
using System.Text.Json;
using CelloManager.Data;

namespace CelloManager.Core.Data;

public sealed record OptionEntry(EntityId Id, string Value, string VerifyData) : IHasId
{
    private static readonly Guid OptionsNameSpace = new(0xC1DA20FC, 0x244F, 0x4A67, 0x92, 0xD5, 0xE1, 0x7, 0x18, 0xE2, 0xD4, 0x94) /* C1DA20FC-244F-4A67-92D5-E10718E2D494 */;
    
    public OptionEntryDb ToDatabase() => new()
                                         { 
                                             Id = Id.ToString(format: null, CultureInfo.InvariantCulture),
                                             Value = Value,
                                             VerifyData = VerifyData,
                                         };

    public static OptionEntry Serialize<TType>(string name, TType value)
    {
        string verifyData = typeof(TType).FullName ?? string.Empty;
        string dataValue = JsonSerializer.Serialize(value);
        EntityId id = EntityId.Create(OptionsNameSpace, name);
        
        return new OptionEntry(id, dataValue, verifyData);
    }

    public TType? Deserialize<TType>()
    {
        string verifyData = typeof(TType).FullName ?? string.Empty;
        return !string.Equals(verifyData, verifyData, StringComparison.Ordinal) 
            ? throw new InvalidOperationException("Invalid data type") 
            : JsonSerializer.Deserialize<TType>(Value.AsSpan());
    }
}