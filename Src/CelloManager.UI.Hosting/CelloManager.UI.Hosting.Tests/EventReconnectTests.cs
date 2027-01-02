// ReSharper disable All

using System.Collections.Concurrent;
using System.IO.Pipelines;
using System.Net;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Channels;
using CelloManager.UI.Hosting.Client.Core;
using ColloManager_Services;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Serialization;
using DynamicData;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Observables.Sse;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Covers the event connection of the client. Virtual time replaces the waiting times between the attempts.</summary>
public sealed class EventReconnectTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
    private static readonly SpoolData First = SpoolData.New("50", "Matt", 2, 5);
    private static readonly SpoolData Second = SpoolData.New("60", "Glanz", 3, 5);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InterruptedConnection_IsOpenedAgainAndDeliversNewValues(bool endsWithError)
    {
        using Fixture fixture = new();
        List<SpoolAmount> amounts = [];
        using IDisposable subscription = fixture.Api.SpoolAmount.Subscribe(amounts.Add);
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)1);

        await fixture.Interrupt(endsWithError);
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)2);

        Assert.Equal([1, 2], amounts.Select(amount => amount.Value));
    }

    [Fact]
    public async Task Reconnect_SubscribesEveryStreamExactlyOnce()
    {
        using Fixture fixture = new();
        Assert.All(fixture.Connection.Subscribers, count => Assert.Equal(1, count));

        await fixture.Interrupt();
        Assert.All(fixture.Connection.Subscribers, count => Assert.Equal(0, count));
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));

        Assert.All(fixture.Connection.Subscribers, count => Assert.Equal(1, count));
    }

    [Fact]
    public async Task Collections_KeepTheirItemsWhileDisconnectedAndDropDeletedOnesAfterwards()
    {
        using Fixture fixture = new();
        using IObservableCache<SpoolData, EntityId> spools = fixture.Api.CurrentSpools.AsObservableCache();
        using IObservableCache<PendingOrder, EntityId> orders = fixture.Api.PendingOrders.AsObservableCache();
        PendingOrder order = PendingOrder.New([First], spool => spool.Amount);
        fixture.Connection.Send(SsEventNames.CurrentSpools, Added(First, Second));
        fixture.Connection.Send(SsEventNames.Orders, new[] { new Change<PendingOrder, EntityId>(ChangeReason.Add, order.Id, order) });

        await fixture.Interrupt();
        Assert.Equal((2, 1), (spools.Count, orders.Count));
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        Assert.Equal((2, 1), (spools.Count, orders.Count));

        // The server sends no event for a collection that became empty, here the orders.
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)1);
        fixture.Connection.Send(SsEventNames.CurrentSpools, Added(Second));

        Assert.Equal(Second, Assert.Single(spools.Items));
        Assert.Empty(orders.Items);
    }

    [Fact]
    public async Task FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce()
    {
        using Fixture fixture = new();
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)1);
        fixture.Connection.IsAvailable = false;
        await fixture.Interrupt();

        int[] delays = [1, 2, 4, 8, 16, 30, 30];
        for (var index = 0; index < delays.Length; index++)
        {
            fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(delays[index]) - TimeSpan.FromMilliseconds(1));
            Assert.Equal(index, fixture.Connection.FailedAttempts);
            fixture.Scheduler.AdvanceBy(TimeSpan.FromMilliseconds(1));
            Assert.Equal(index + 1, fixture.Connection.FailedAttempts);
        }

        // Far more attempts than the 100 after which the connection was given up before.
        fixture.Scheduler.AdvanceBy(TimeSpan.FromHours(2));
        fixture.Connection.IsAvailable = true;
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(30));
        Assert.All(fixture.Connection.Subscribers, count => Assert.Equal(1, count));
        await fixture.WaitForErrors(1);

        // A restored connection starts again with a short delay and a new message.
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)2);
        await fixture.Interrupt();
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        Assert.All(fixture.Connection.Subscribers, count => Assert.Equal(1, count));
        await fixture.WaitForErrors(2);
    }

    [Fact]
    public async Task SilentConnection_IsReplacedAfterThirtySeconds()
    {
        using Fixture fixture = new();
        for (var tick = 0; tick < 5; tick++)
        {
            fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(20));
            fixture.Connection.Send(nameof(EventTick), new EventTick(TimeSpan.Zero, DateTimeOffset.UnixEpoch));
        }

        Assert.Equal(1, fixture.Connection.Sessions);

        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(31));

        Assert.Equal(2, fixture.Connection.Sessions);
        await fixture.WaitForErrors(1);
    }

    [Fact]
    public async Task InvalidPayload_IsReportedWithoutEndingTheConnection()
    {
        using Fixture fixture = new();
        List<SpoolAmount> amounts = [];
        using IDisposable subscription = fixture.Api.SpoolAmount.Subscribe(amounts.Add);

        await Task.Run(() => fixture.Connection.SendRaw(SsEventNames.SpoolAmount, "{"), TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)4);

        Assert.Equal(4, Assert.Single(amounts).Value);
        Assert.Equal(1, fixture.Connection.Sessions);
        await fixture.WaitForErrors(1);
    }

    [Fact]
    public async Task Dispose_StopsReconnecting()
    {
        using Fixture fixture = new();
        await fixture.Interrupt();

        fixture.Api.Dispose();
        fixture.Scheduler.AdvanceBy(TimeSpan.FromMinutes(5));

        Assert.All(fixture.Connection.Subscribers, count => Assert.Equal(0, count));
    }

    [Fact]
    public async Task Reconnect_ReplacesTheServerLog()
    {
        using Fixture fixture = new();
        LogEntry old = new(EntityId.CreateNew(), DateTimeOffset.UtcNow, LogSeverity.Error, "Test", "old");
        LogEntry kept = old with { Id = EntityId.CreateNew(), Message = "kept" };
        using IObservableCache<LogEntry, EntityId> log = fixture.Api.ServerLog.AsObservableCache();
        fixture.Connection.Send(SsEventNames.ServerLog, Logged(old, kept));
        Assert.Equal(2, log.Count);

        await fixture.Interrupt();
        Assert.Equal(2, log.Count);
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.ServerLog, Logged(kept));

        Assert.Equal(kept, Assert.Single(log.Items));
    }

    [Fact]
    public void OrderLevels_ReachEarlyAndLateSubscribers()
    {
        using Fixture fixture = new();
        OrderLevelSettings first = new([new OrderLevel(1, 2)]);
        OrderLevelSettings second = new([new OrderLevel(1, 1), new OrderLevel(5, 3)]);
        List<OrderLevelSettings> early = [];
        List<OrderLevelSettings> late = [];
        using IDisposable earlySubscription = fixture.Api.OrderLevelSettings.Subscribe(early.Add);

        fixture.Connection.Send(SsEventNames.OrderLevelSettings, first);
        fixture.Connection.Send(SsEventNames.OrderLevelSettings, second);
        using IDisposable lateSubscription = fixture.Api.OrderLevelSettings.Subscribe(late.Add);

        Assert.Equal([first, second], early);
        Assert.Equal([second], late);
    }

    [Fact]
    public async Task TypesOfFinishing_StayUntilTheNextListArrives()
    {
        using Fixture fixture = new();
        List<FinishingList> early = [];
        List<FinishingList> late = [];
        using IDisposable earlySubscription = fixture.Api.JobFinishing.Subscribe(early.Add);
        fixture.Connection.Send(SsEventNames.JobFinishing, new FinishingList(["Arbeit A", "Arbeit B"]));

        await fixture.Interrupt();
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)1);
        Assert.Single(early);
        fixture.Connection.Send(SsEventNames.JobFinishing, FinishingList.Empty);
        using IDisposable lateSubscription = fixture.Api.JobFinishing.Subscribe(late.Add);

        Assert.Equal([["Arbeit A", "Arbeit B"], []], early.Select(list => list.Entries));
        Assert.Empty(Assert.Single(late).Entries);
    }

    /// <summary>Otherwise the consumption of the jobs would flicker with every interruption.</summary>
    [Fact]
    public async Task SurchargeAndRollLengths_StayUntilTheNextValuesArrive()
    {
        using Fixture fixture = new();
        RollLengthList lengths = new([new RollLength(First.Category, 3000)]);
        List<ConsumptionSettings> surcharges = [];
        List<RollLengthList> early = [];
        List<RollLengthList> late = [];
        using IDisposable surchargeSubscription = fixture.Api.JobConsumption.Subscribe(surcharges.Add);
        using IDisposable earlySubscription = fixture.Api.RollLengths.Subscribe(early.Add);
        fixture.Connection.Send(SsEventNames.JobConsumption, new ConsumptionSettings(2.5m));
        fixture.Connection.Send(SsEventNames.RollLengths, lengths);

        await fixture.Interrupt();
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)1);
        Assert.Equal(new ConsumptionSettings(2.5m), Assert.Single(surcharges));
        Assert.Equal(lengths.Entries, Assert.Single(early).Entries);
        fixture.Connection.Send(SsEventNames.JobConsumption, new ConsumptionSettings(5));
        fixture.Connection.Send(SsEventNames.RollLengths, RollLengthList.Empty);
        using IDisposable lateSubscription = fixture.Api.RollLengths.Subscribe(late.Add);

        Assert.Equal([new ConsumptionSettings(2.5m), new ConsumptionSettings(5)], surcharges);
        Assert.Equal([1, 0], early.Select(list => list.Entries.Count));
        Assert.Empty(Assert.Single(late).Entries);
    }

    /// <summary>The list stays visible during an interruption, and an empty one replaces it afterwards.</summary>
    [Fact]
    public async Task Jobs_StayUntilTheNextListArrives()
    {
        using Fixture fixture = new();
        List<JobList> early = [];
        List<JobList> late = [];
        JobPart part = new(EntityId.CreateNew(), null, First.Name, First.Category, 1, 70m, 100m, 1);
        JobList first = new([new Job(EntityId.CreateNew(), EntityId.CreateNew(), "4711", null, new DateOnly(2027, 1, 8), JobUrgency.Rush, [part])], EntityId.CreateNew());
        using IDisposable earlySubscription = fixture.Api.Jobs.Subscribe(early.Add);
        fixture.Connection.Send(SsEventNames.Jobs, first);

        await fixture.Interrupt();
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.SpoolAmount, (SpoolAmount)1);
        Assert.Equal("4711", Assert.Single(Assert.Single(early).Open).Name);
        fixture.Connection.Send(SsEventNames.Jobs, new JobList([], first.CompletedVersion));
        using IDisposable lateSubscription = fixture.Api.Jobs.Subscribe(late.Add);

        Assert.Equal([1, 0], early.Select(list => list.Open.Count));
        Assert.Empty(Assert.Single(late).Open);
    }

    /// <summary>Feedback that was deleted while the connection was lost must disappear.</summary>
    [Fact]
    public async Task Feedback_IsReplacedAfterAReconnect()
    {
        using Fixture fixture = new();
        using IObservableCache<FeedbackEntry, EntityId> received = fixture.Api.Feedback.AsObservableCache();
        List<FeedbackRetention> retentions = [];
        using IDisposable subscription = fixture.Api.FeedbackRetention.Subscribe(retentions.Add);
        FeedbackEntry deleted = CreateFeedback("Gelöscht");
        FeedbackEntry kept = CreateFeedback("Bleibt");
        fixture.Connection.Send(SsEventNames.Feedback, new[] { deleted, kept }.Select(entry => new Change<FeedbackEntry, EntityId>(ChangeReason.Add, entry.Id, entry)).ToArray());
        fixture.Connection.Send(SsEventNames.FeedbackRetention, new FeedbackRetention(7));
        Assert.Equal(2, received.Count);

        await fixture.Interrupt(true);
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.Feedback, new[] { new Change<FeedbackEntry, EntityId>(ChangeReason.Add, kept.Id, kept) });

        Assert.Equal(["Bleibt"], received.Items.Select(entry => entry.Text));
        Assert.Equal([new FeedbackRetention(7)], retentions);

        static FeedbackEntry CreateFeedback(string text)
            => new(EntityId.CreateNew(), FeedbackKind.Problem, text, null, DateTimeOffset.UnixEpoch, new FeedbackContext("1", "x", "/", "y", []), FeedbackState.New, null, null);
    }

    [Fact]
    public async Task DatabaseCare_ReachesLateSubscribersAndIsUpdatedAfterAReconnect()
    {
        using Fixture fixture = new();
        fixture.Connection.Send(SsEventNames.DatabaseCare, new DatabaseCareStatus(new DatabaseUsage(100, 50), IsCompacting: true));
        List<DatabaseCareStatus> received = [];
        using IDisposable subscription = fixture.Api.DatabaseCare.Subscribe(received.Add);

        await fixture.Interrupt(true);
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.DatabaseCare, new DatabaseCareStatus(new DatabaseUsage(50, 0)));

        Assert.Equal([new DatabaseCareStatus(new DatabaseUsage(100, 50), IsCompacting: true), new DatabaseCareStatus(new DatabaseUsage(50, 0))], received);
    }

    [Fact]
    public async Task HttpsStatus_ReachesLateSubscribersAndIsUpdatedAfterAReconnect()
    {
        using Fixture fixture = new();
        HttpsStatus running = new(HttpsState.Running, new HttpsSettings(true), "https://PC:5001");
        fixture.Connection.Send(SsEventNames.HttpsStatus, running);
        List<HttpsStatus> received = [];
        using IDisposable subscription = fixture.Api.HttpsStatus.Subscribe(received.Add);

        await fixture.Interrupt(true);
        fixture.Scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
        fixture.Connection.Send(SsEventNames.HttpsStatus, running with { State = HttpsState.Faulted, Problem = "Grund" });

        Assert.Equal([running, running with { State = HttpsState.Faulted, Problem = "Grund" }], received);
    }

    [Fact]
    public void MailTemplates_ReachEarlyAndLateSubscribers()
    {
        using Fixture fixture = new();
        MailTemplate template = new(EntityId.CreateNew(), "Büro", "", "Betreff", [], [], "", "Text");
        List<MailTemplateList> early = [];
        List<MailTemplateList> late = [];
        using IDisposable earlySubscription = fixture.Api.MailTemplates.Subscribe(early.Add);

        fixture.Connection.Send(SsEventNames.MailTemplates, new MailTemplateList([], false));
        fixture.Connection.Send(SsEventNames.MailTemplates, new MailTemplateList([template], true));
        using IDisposable lateSubscription = fixture.Api.MailTemplates.Subscribe(late.Add);

        Assert.Equal([false, true], early.Select(templates => templates.IsReadable));
        Assert.Equal(template, Assert.Single(Assert.Single(late).Templates));
    }

    [Fact]
    public async Task InterruptedConnection_IsReportedAsWarning()
    {
        using Fixture fixture = new();

        await fixture.Interrupt();
        await fixture.WaitForErrors(1);

        Assert.Equal(LogSeverity.Warning, Assert.Single(fixture.Errors).Severity);
    }

    [Fact]
    public async Task RealSseConnection_OpensOneRequestPerSessionAndReadsTheStateAgain()
    {
        using StreamingHandler handler = new();
        using HttpClient client = new(handler);
        SseConnection sse = new(client, new Uri("http://localhost/api/Events"), new SseConnectionOptions { AutoReconnect = false, ShareConnection = true });
        HistoricalScheduler scheduler = new();
        ErrorDispatcher dispatcher = new(NullLoggerFactory.Instance);
        EventApi api = new(SseService.For<IEventApiConnection>(sse), dispatcher, Options.Create(CreateClientOptions()), scheduler);
        using IObservableCache<SpoolData, EntityId> spools = api.CurrentSpools.AsObservableCache();

        PipeWriter first = await handler.NextSession();
        await Write(first, SsEventNames.CurrentSpools, Added(First, Second));
        await WaitUntil(() => spools.Count == 2);

        await first.CompleteAsync();
        await WaitUntil(() =>
                        {
                            scheduler.AdvanceBy(TimeSpan.FromSeconds(1));
                            return handler.Requests == 2;
                        });
        PipeWriter second = await handler.NextSession();
        await Write(second, SsEventNames.CurrentSpools, Added(Second));

        await WaitUntil(() => spools.Count == 1);
        Assert.Equal(Second, Assert.Single(spools.Items));
        Assert.Equal(2, handler.Requests);
    }

    private static Change<SpoolData, EntityId>[] Added(params SpoolData[] spools)
        => [.. spools.Select(spool => new Change<SpoolData, EntityId>(ChangeReason.Add, spool.Id, spool))];

    private static Change<LogEntry, EntityId>[] Logged(params LogEntry[] entries)
        => [.. entries.Select(entry => new Change<LogEntry, EntityId>(ChangeReason.Add, entry.Id, entry))];

    private static async Task Write<T>(PipeWriter writer, string name, T value)
        => await writer.WriteAsync(Encoding.UTF8.GetBytes($"event: {name}\ndata: {JsonSerializer.Serialize(value, CreateClientOptions())}\n\n"), TestContext.Current.CancellationToken);

    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + Limit;
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The expected state was not reached in time");
            await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
        }
    }

    // Mirrors the client's Program.cs.
    private static JsonSerializerOptions CreateClientOptions()
    {
        JsonSerializerOptions options = new()
                                        {
                                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                                            TypeInfoResolver = JsonTypeInfoResolver.Combine(SerializerContext.Instance),
                                        };
        options.Converters.Add(new VogenTypesFactory());
        options.Converters.Add(new ChangeJsonConverterFactory());
        return options;
    }

    private sealed class Fixture : IDisposable
    {
        private readonly ErrorDispatcher _dispatcher = new(NullLoggerFactory.Instance);
        private readonly ConcurrentQueue<ErrorMessage> _errors = new();

        public Fixture()
        {
            _dispatcher.Errors.Subscribe(_errors.Enqueue);
            Connection = new FakeConnection(Scheduler);
            Api = new EventApi(Connection, _dispatcher, Options.Create(CreateClientOptions()), Scheduler);
        }

        public HistoricalScheduler Scheduler { get; } = new();

        public FakeConnection Connection { get; }

        public EventApi Api { get; }

        public IReadOnlyCollection<ErrorMessage> Errors => _errors;

        // On another thread with a limit, because reconnecting must not block the caller.
        public Task Interrupt(bool withError = true)
            => Task.Run(() => Connection.Interrupt(withError)).WaitAsync(Limit, TestContext.Current.CancellationToken);

        public async Task WaitForErrors(int count)
        {
            await WaitUntil(() => _errors.Count >= count);
            await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
            Assert.Equal(count, _errors.Count);
        }

        public void Dispose()
        {
            Api.Dispose();
            _dispatcher.Dispose();
        }
    }

    /// <summary>Behaves like the shared connection: an interruption reaches every subscribed stream.</summary>
    private sealed class FakeConnection(IScheduler scheduler) : IEventApiConnection
    {
        private static readonly string[] Names =
        [
            SsEventNames.CurrentSpools, SsEventNames.KnownSpools, SsEventNames.SpoolAmount, SsEventNames.CompledPrice,
            SsEventNames.CanOrder, SsEventNames.Orders, SsEventNames.ServerLog, SsEventNames.OrderMailSettings, SsEventNames.OrderLevelSettings,
            SsEventNames.MailTemplates, SsEventNames.UpdateStatus, SsEventNames.StockHistoryFoils, SsEventNames.UndoSettings,
            SsEventNames.Feedback, SsEventNames.FeedbackRetention, SsEventNames.Jobs, SsEventNames.JobRetention, SsEventNames.JobFinishing, SsEventNames.JobConsumption, SsEventNames.RollLengths, SsEventNames.DatabaseCare, SsEventNames.HttpsStatus, nameof(EventTick),
        ];

        private readonly HashSet<DateTimeOffset> _failures = [];
        private readonly Dictionary<string, List<IObserver<string>>> _streams = Names.ToDictionary(name => name, _ => new List<IObserver<string>>());

        public bool IsAvailable { get; set; } = true;

        // Streams that fail at the same time belong to one attempt.
        public int FailedAttempts => _failures.Count;

        public int Sessions { get; private set; }

        public IEnumerable<int> Subscribers => _streams.Values.Select(stream => stream.Count);

        public IObservable<string> CurrentSpools => Open(SsEventNames.CurrentSpools);

        public IObservable<string> KnownCategorys => Open(SsEventNames.KnownSpools);

        public IObservable<string> SpoolAmount => Open(SsEventNames.SpoolAmount);

        public IObservable<string> CompledPrice => Open(SsEventNames.CompledPrice);

        public IObservable<string> CanOrder => Open(SsEventNames.CanOrder);

        public IObservable<string> PendingOrders => Open(SsEventNames.Orders);

        public IObservable<string> ServerLog => Open(SsEventNames.ServerLog);

        public IObservable<string> OrderMailSettings => Open(SsEventNames.OrderMailSettings);

        public IObservable<string> OrderLevelSettings => Open(SsEventNames.OrderLevelSettings);

        public IObservable<string> MailTemplates => Open(SsEventNames.MailTemplates);

        public IObservable<string> UpdateStatus => Open(SsEventNames.UpdateStatus);

        public IObservable<string> StockHistoryFoils => Open(SsEventNames.StockHistoryFoils);

        public IObservable<string> UndoSettings => Open(SsEventNames.UndoSettings);

        public IObservable<string> Feedback => Open(SsEventNames.Feedback);

        public IObservable<string> FeedbackRetention => Open(SsEventNames.FeedbackRetention);

        public IObservable<string> Jobs => Open(SsEventNames.Jobs);

        public IObservable<string> JobRetention => Open(SsEventNames.JobRetention);

        public IObservable<string> JobFinishing => Open(SsEventNames.JobFinishing);

        public IObservable<string> JobConsumption => Open(SsEventNames.JobConsumption);

        public IObservable<string> RollLengths => Open(SsEventNames.RollLengths);

        public IObservable<string> DatabaseCare => Open(SsEventNames.DatabaseCare);

        public IObservable<string> HttpsStatus => Open(SsEventNames.HttpsStatus);

        public IObservable<string> EventTick => Open(nameof(EventTick));

        public void Send<T>(string name, T value) => SendRaw(name, JsonSerializer.Serialize(value, CreateClientOptions()));

        public void SendRaw(string name, string data)
        {
            foreach (IObserver<string> observer in _streams[name].ToArray())
            {
                observer.OnNext(data);
            }
        }

        public void Interrupt(bool withError)
        {
            IObserver<string>[] observers = [.. _streams.Values.SelectMany(stream => stream)];
            foreach (List<IObserver<string>> stream in _streams.Values)
            {
                stream.Clear();
            }

            foreach (IObserver<string> observer in observers)
            {
                if(withError)
                {
                    observer.OnError(new HttpRequestException("interrupted"));
                }
                else
                {
                    observer.OnCompleted();
                }
            }
        }

        private IObservable<string> Open(string name)
            => Observable.Create<string>(observer =>
                                         {
                                             if(!IsAvailable)
                                             {
                                                 _failures.Add(scheduler.Now);
                                                 observer.OnError(new HttpRequestException("unavailable"));
                                                 return () => { };
                                             }

                                             if(Subscribers.All(count => count == 0))
                                             {
                                                 Sessions++;
                                             }

                                             _streams[name].Add(observer);
                                             return () => _streams[name].Remove(observer);
                                         });
    }

    private sealed class StreamingHandler : HttpMessageHandler
    {
        private readonly Channel<PipeWriter> _sessions = Channel.CreateUnbounded<PipeWriter>();
        private int _requests;

        public int Requests => Volatile.Read(ref _requests);

        public Task<PipeWriter> NextSession()
            => _sessions.Reader.ReadAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(Limit, TestContext.Current.CancellationToken);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requests);
            Pipe pipe = new();
            HttpResponseMessage response = new(HttpStatusCode.OK) { Content = new StreamContent(pipe.Reader.AsStream()) };
            response.Content.Headers.ContentType = new("text/event-stream");
            _sessions.Writer.TryWrite(pipe.Writer);
            return Task.FromResult(response);
        }
    }
}
