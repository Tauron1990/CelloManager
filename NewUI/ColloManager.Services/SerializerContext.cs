using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using ColloManager_Services;
using ColloManager.Services.Data;

namespace ColloManager.Services;

[JsonSerializable(typeof(SpoolData[]))]
[JsonSerializable(typeof(OrderedSpoolList))]
[JsonSerializable(typeof(ImmutableList<OrderedSpoolList>))]
public sealed partial class SerializerContext : JsonSerializerContext
{
    public static SerializerContext Instance { get; }
        = new(new JsonSerializerOptions
              {
                  WriteIndented = true,
                  Converters = { new VogenTypesFactory(), },
              });
}