// ReSharper disable All

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Logic.Updates;
using ColloManager.Services.Serialization;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class UpdateStatusSerializationTests
{
    private static readonly DateTimeOffset Time = new(2026, 12, 31, 10, 20, 30, TimeSpan.Zero);

    [Fact]
    public void RoundTripsAStatusWithAllValues()
    {
        UpdateStatus status = new(
            "2.2.0",
            new UpdateRelease("2.10.0", "### Neu\n<script>alert('ä')</script>", Time, "https://github.com/Tauron1990/CelloManager/releases/tag/v2.10.0"),
            UpdateObstacle.StartScriptOutdated,
            Time,
            "nicht erreichbar",
            UpdateStep.Downloading,
            42,
            "Prüfsumme",
            new UpdateResult("2.9.0", Time, "zu langsam"));

        Assert.Equal(status, RoundTrip(status));
    }

    [Fact]
    public void RoundTripsAStatusWithoutOptionalValues() => Assert.Equal(new UpdateStatus("2.2.0"), RoundTrip(new UpdateStatus("2.2.0")));

    private static UpdateStatus RoundTrip(UpdateStatus value)
    {
        string json = JsonSerializer.Serialize(value, CreateServerOptions());
        return JsonSerializer.Deserialize(json, (JsonTypeInfo<UpdateStatus>)CreateClientOptions().GetTypeInfo(typeof(UpdateStatus)))!;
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
