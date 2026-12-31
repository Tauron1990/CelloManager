// ReSharper disable All

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class PdfFileSerializationTests
{
    [Fact]
    public void FileOfTheServerArrivesUnchangedInTheClient()
    {
        byte[] content = [.. Enumerable.Range(0, 100_000).Select(number => (byte)(number * 7))];

        string json = JsonSerializer.Serialize(new PdfFile("Folienbestand-2026-12-31.pdf", content), CreateServerOptions());
        PdfFile file = JsonSerializer.Deserialize(json, (JsonTypeInfo<PdfFile>)CreateClientOptions().GetTypeInfo(typeof(PdfFile)))!;

        Assert.Equal("Folienbestand-2026-12-31.pdf", file.Name);
        Assert.Equal(content, file.Content);
    }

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
