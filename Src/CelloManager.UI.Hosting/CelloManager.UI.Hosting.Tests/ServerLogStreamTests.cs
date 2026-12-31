// ReSharper disable All

using System.Reactive.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Covers the way of a server log entry to the browser, read with the serializer options of the client.</summary>
public sealed class ServerLogStreamTests
{
    private const string Category = "CelloManager.Test.Importer";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(8);

    [Fact]
    public async Task EntriesBeforeAndAfterTheConnectionArrive()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        ILogger logger = Logger(factory);
        logger.LogWarning("before {Number}", 1);
        await using LogReader reader = await LogReader.Open(factory);

        LogEntry before = await reader.Next("before 1");
        logger.LogError("after");
        LogEntry after = await reader.Next("after");

        Assert.Equal(LogSeverity.Warning, before.Severity);
        Assert.Equal(LogSeverity.Error, after.Severity);
        Assert.Contains("Importer", before.Source, StringComparison.Ordinal);
        Assert.True((DateTimeOffset.UtcNow - after.Time).Duration() < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task InformationIsNotCollected()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        ILogger logger = Logger(factory);
        logger.LogInformation("only information");
        logger.LogCritical("critical");
        await using LogReader reader = await LogReader.Open(factory);

        LogEntry critical = await reader.Next("critical");

        Assert.Equal(LogSeverity.Error, critical.Severity);
        Assert.DoesNotContain(reader.Received, entry => entry.Message.Contains("only information", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExceptionIsDescribedWithoutItsStackTrace()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        Logger(factory).LogError(Thrown("disk is full"), "Saving failed");
        await using LogReader reader = await LogReader.Open(factory);

        LogEntry entry = await reader.Next("Saving failed");

        Assert.Contains(nameof(InvalidOperationException), entry.Message, StringComparison.Ordinal);
        Assert.Contains("disk is full", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(Thrown), entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LongTextIsCut()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        Logger(factory).LogError(new InvalidOperationException(new string('x', 5000)), "long text");
        await using LogReader reader = await LogReader.Open(factory);

        Assert.Equal(2000, (await reader.Next("long text")).Message.Length);
    }

    [Fact]
    public async Task RejectedCrossOriginRequestIsReported()
    {
        await using IsolatedHostFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        using HttpRequestMessage request = new(HttpMethod.Post, "/api/order-manager/place-order");
        request.Headers.Add("Origin", "http://evil.example");
        using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        await using LogReader reader = await LogReader.Open(factory);

        Assert.Equal(LogSeverity.Warning, (await reader.Next("http://evil.example")).Severity);
    }

    private static Exception Thrown(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (InvalidOperationException error)
        {
            return error;
        }
    }

    private static ILogger Logger(IsolatedHostFactory factory) => factory.Services.GetRequiredService<ILoggerFactory>().CreateLogger(Category);

    private static IsolatedHostFactory CreateFactory() => new(DispatchProxy.Create<ISpoolManager, SilentSpoolManager>());

    private sealed class LogReader(HttpClient client, HttpResponseMessage response, StreamReader reader) : IAsyncDisposable
    {
        public List<LogEntry> Received { get; } = [];

        public static async Task<LogReader> Open(IsolatedHostFactory factory)
        {
            HttpClient client = factory.CreateClient();
            HttpResponseMessage response = await client.GetAsync("/api/Events", HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken)
                                                       .WaitAsync(Limit, TestContext.Current.CancellationToken);
            return new LogReader(client, response, new StreamReader(await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken)));
        }

        /// <summary>Reads until an entry with the text arrives.</summary>
        public async Task<LogEntry> Next(string text)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            timeout.CancelAfter(Limit);
            while (true)
            {
                if(Received.Find(entry => entry.Message.Contains(text, StringComparison.Ordinal)) is { } found)
                {
                    return found;
                }

                if(await reader.ReadLineAsync(timeout.Token) == $"event: {SsEventNames.ServerLog}")
                {
                    string data = (await reader.ReadLineAsync(timeout.Token))!["data: ".Length..];
                    var type = (JsonTypeInfo<Change<LogEntry, EntityId>[]>)ClientOptions().GetTypeInfo(typeof(Change<LogEntry, EntityId>[]));
                    Received.AddRange(JsonSerializer.Deserialize(data, type)!.Select(change => change.Current));
                }
            }
        }

        public ValueTask DisposeAsync()
        {
            reader.Dispose();
            response.Dispose();
            client.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    // Mirrors the client's Program.cs.
    private static JsonSerializerOptions ClientOptions()
        => new()
           {
               PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
               TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
               Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
           };

    private class SilentSpoolManager : DispatchProxy
    {
        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name switch
            {
                $"get_{nameof(ISpoolManager.CurrentSpools)}" => Observable.Never<IChangeSet<ReadySpoolModel, EntityId>>(),
                $"get_{nameof(ISpoolManager.KnowenCategorys)}" => Observable.Never<IChangeSet<SpoolCategory, SpoolCategory>>(),
                $"get_{nameof(ISpoolManager.Count)}" => Observable.Never<SpoolAmount>(),
                _ => throw new NotSupportedException($"Unexpected spool-manager call: {targetMethod?.Name}"),
            };
    }
}
