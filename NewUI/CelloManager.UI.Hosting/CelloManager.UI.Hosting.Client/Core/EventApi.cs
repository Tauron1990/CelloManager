using System.Diagnostics.CodeAnalysis;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Hosting.Client.Core;

[Disposable]
public sealed partial class EventApi : IEventApi
{
    private readonly ErrorDispatcher _dispatcher;
    private readonly IntermediateCache<SpoolCategory, SpoolCategory> _knowenCategorys = new();
    private readonly IntermediateCache<PendingOrder, EntityId> _pendingOrders = new();
    private readonly IntermediateCache<SpoolData, EntityId> _readySpools = new();

    [Dispose] private readonly CompositeDisposable _subscriptions = new();

    public EventApi(IEventApiConnection connection, ErrorDispatcher dispatcher, IOptions<JsonSerializerOptions> options, IScheduler? scheduler = null)
    {
        _dispatcher = dispatcher;
        JsonSerializerOptions json = options.Value;

        SpoolAmount = ConnectSimple(nameof(connection.SpoolAmount), Parse<SpoolAmount>(connection.SpoolAmount, json));
        CompledPrice = ConnectSimple(nameof(connection.CompledPrice), Parse<SpoolPrice>(connection.CompledPrice, json));
        CanOrder = ConnectSimple(nameof(connection.CanOrder), Parse<bool>(connection.CanOrder, json));

        ConnectComplex(nameof(connection.CurrentSpools), Parse<Change<SpoolData, EntityId>[]>(connection.CurrentSpools, json), _readySpools);
        ConnectComplex(nameof(connection.KnownCategorys), Parse<Change<SpoolCategory, SpoolCategory>[]>(connection.KnownCategorys, json), _knowenCategorys);
        ConnectComplex(nameof(connection.PendingOrders), Parse<Change<PendingOrder, EntityId>[]>(connection.PendingOrders, json), _pendingOrders);
    }

    public IObservable<IChangeSet<SpoolData, EntityId>> CurrentSpools => _readySpools.Connect();

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys => _knowenCategorys.Connect();

    public IObservable<SpoolAmount> SpoolAmount { get; }

    public IObservable<SpoolPrice> CompledPrice { get; }

    public IObservable<bool> CanOrder { get; }

    public IObservable<IChangeSet<PendingOrder, EntityId>> PendingOrders => _pendingOrders.Connect();

    private static IObservable<TType> Parse<TType>(IObservable<string> source, JsonSerializerOptions options)
    {
        var typeInfo = (JsonTypeInfo<TType>)options.GetTypeInfo(typeof(TType));
        return source.Select(data => JsonSerializer.Deserialize(data, typeInfo)
                                  ?? throw new JsonException("The SSE payload was deserialized to null."));
    }

    private IObservable<TType> ConnectSimple<TType>(string name, IObservable<TType> observable)
        => Protect(observable, name)
          .Replay(1).AutoConnect(0, d => _subscriptions.Add(d));

    private void ConnectComplex<TData, TId>(string name, IObservable<Change<TData, TId>[]> observable, IntermediateCache<TData, TId> cache)
        where TId : notnull
        where TData : notnull
    {
        Protect(observable.Select(changes => new ChangeSet<TData, TId>(changes)), name, cache.Clear)
           .Subscribe(s => cache.Edit(e => e.Clone(s)))
           .DisposeWith(_subscriptions);
    }

    private IObservable<TData> Protect<TData>(IObservable<TData> observable, string name, Action? reconnect = null)
    {
        reconnect ??= () => { };

        return Observable.Create<TData>(o => new ReconnectingSink<TData>(name, observable, o, _dispatcher, reconnect).Init());
    }

    private sealed class ReconnectingSink<TData>(string name, IObservable<TData> observable, IObserver<TData> observer, ErrorDispatcher dispatcher, Action reconnect) : IDisposable
    {
        private readonly ResiliencePipeline _pipeline = new ResiliencePipelineBuilder()
                                                       .AddRetry(new RetryStrategyOptions
                                                                 {
                                                                     BackoffType = DelayBackoffType.Exponential,
                                                                     Delay = TimeSpan.FromSeconds(1),
                                                                     MaxRetryAttempts = 100,
                                                                     UseJitter = true,
                                                                     MaxDelay = TimeSpan.FromSeconds(30),
                                                                 })
                                                       .Build();

        private readonly SerialDisposable _serialDisposable = new();

        private Simulator? _simulator;

        public void Dispose() => _serialDisposable.Dispose();

        [MemberNotNull(nameof(_simulator))]
        public IDisposable Init()
        {
            _simulator = new Simulator(
                name,
                _pipeline,
                dispatcher,
                observer,
                () =>
                {
                    reconnect();
                    Connect();
                },
                reconnect);
            _pipeline.Execute(a => a(), Connect);
            return this;
        }

        private void Connect()
        {
            _serialDisposable.Disposable = observable.Subscribe(_simulator!);
        }

        private sealed class Simulator(string name, ResiliencePipeline pipeline, ErrorDispatcher dispatcher, IObserver<TData> observer, Action reconnect, Action criticalError) : IObserver<TData>
        {
            public void OnCompleted()
            {
                dispatcher.Send(new ErrorMessage(name, "Unerwarteter Verbindunsabruch"));
                TryReconnect(new InvalidOperationException("Unerwarteter Verbindunsabruch"));
            }

            public void OnError(Exception error)
            {
                dispatcher.Send(error);
                TryReconnect(error);
            }

            public void OnNext(TData value)
            {
                try
                {
                    pipeline.Execute(static s => s.observer.OnNext(s.value), (observer, value));
                }
                catch (Exception error)
                {
                    dispatcher.Send(error);
                    observer.OnError(error);
                }
            }

            private void TryReconnect(Exception error)
            {
                try
                {
                    pipeline.Execute(e => ExceptionDispatchInfo.Capture(e).Throw(), error);
                    pipeline.Execute(a => a(), reconnect);
                }
                catch (Exception e)
                {
                    dispatcher.Send(e);
                    criticalError();
                    observer.OnError(e);
                }
            }
        }
    }
}