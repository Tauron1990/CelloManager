// ReSharper disable All

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class InventoryDataSerializationTests
{
    [Fact]
    public void ExportUsesTheDocumentedFieldNames()
    {
        InventoryData data = new([SpoolData.New("50", "Matt", 2, SpoolAmount.NotSet)], [PriceDefinition.New("Matt", 3.5, 10)]);

        using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(data, SerializerContext.Instance.InventoryData));

        JsonElement foil = Assert.Single(json.RootElement.GetProperty("Spools").EnumerateArray());
        Assert.Equal(-1, foil.GetProperty("NeedAmount").GetInt32());
        JsonElement price = Assert.Single(json.RootElement.GetProperty("Prices").EnumerateArray());
        Assert.Equal(("Matt", 3.5, 10d), (price.GetProperty("Name").GetString(), price.GetProperty("Price").GetDouble(), price.GetProperty("Lenght").GetDouble()));
    }

    [Fact]
    public void RoundTripsAFolder()
    {
        ImportFolderContent content = new(
            @"C:\Import\Ä",
            null,
            [
                new ImportFileEntry(@"C:\Import\Ä\Sub", "Sub", ImportEntryKind.Folder, 0, null),
                new ImportFileEntry(@"C:\Import\Ä\App.db", "App.db", ImportEntryKind.LegacyDatabase, long.MaxValue, DateTimeOffset.UtcNow),
            ]);

        ImportFolderContent read = JsonSerializer.Deserialize(
            JsonSerializer.Serialize(content, ServerOptions()),
            (JsonTypeInfo<ImportFolderContent>)ClientOptions().GetTypeInfo(typeof(ImportFolderContent)))!;

        Assert.Equal((content.Path, content.ParentPath), (read.Path, read.ParentPath));
        Assert.Equal(content.Entries, read.Entries);
    }

    private static JsonSerializerOptions ServerOptions()
        => new(JsonSerializerDefaults.Web)
           {
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance, new DefaultJsonTypeInfoResolver()),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };

    private static JsonSerializerOptions ClientOptions()
        => new()
           {
               PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };
}
