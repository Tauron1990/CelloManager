// ReSharper disable All

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Serialization;
using DynamicData;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class LogEntrySerializationTests
{
    [Fact]
    public void RoundTripsAddedEntry()
    {
        LogEntry entry = new(EntityId.CreateNew(), DateTimeOffset.UtcNow, LogSeverity.Warning, "Import", "Zeile 1\n\"Ä\"");
        Change<LogEntry, EntityId>[] changes = [new(ChangeReason.Add, entry.Id, entry)];

        Assert.Equal(entry, Assert.Single(Read<Change<LogEntry, EntityId>[]>(JsonSerializer.Serialize(changes, ServerOptions()))).Current);
    }

    [Theory]
    [InlineData(LogSeverity.Error)]
    [InlineData(LogSeverity.Warning)]
    public void RoundTripsTheSeverityOfAMessage(LogSeverity severity)
    {
        ErrorMessage message = new("Import", "Text", severity);

        Assert.Equal(message, Read<ErrorMessage>(JsonSerializer.Serialize(message, ServerOptions())));
    }

    [Fact]
    public void MessageWithoutSeverityIsAnError()
        => Assert.Equal(LogSeverity.Error, Read<ErrorMessage>("""{"name":"Import","message":"Text"}""").Severity);

    private static TValue Read<TValue>(string json)
        => JsonSerializer.Deserialize(json, (JsonTypeInfo<TValue>)ClientOptions().GetTypeInfo(typeof(TValue)))!;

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
