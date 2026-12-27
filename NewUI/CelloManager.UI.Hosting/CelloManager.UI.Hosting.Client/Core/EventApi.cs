using System.Diagnostics.CodeAnalysis;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Runtime.ExceptionServices;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Polly;
using Polly.Retry;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Hosting.Client.Core;

[Disposable]
public sealed partial class EventApi : IEventApi
{
    private readonly ErrorDispatcher _dispatcher;

    [Dispose]
    private readonly CompositeDisposable _subscriptions = new();
    private readonly IntermediateCache<ReadySpoolModel, EntityId> _readySpools = new();
    private readonly IntermediateCache<SpoolCategory, SpoolCategory> _knowenCategorys = new();
    private readonly IntermediateCache<PendingOrder, EntityId> _pendingOrders = new();
    
    public EventApi(IEventApiConnection connection, ErrorDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        SpoolAmount = ConnectSimple(nameof(connection.SpoolAmount), connection.SpoolAmount);
        CompledPrice = ConnectSimple(nameof(connection.CompledPrice), connection.CompledPrice);
        CanOrder = ConnectSimple(nameof(connection.CanOrder), connection.CanOrder);
        
        ConnectComplex(nameof(connection.CurrentSpools), connection.CurrentSpools, _readySpools);
        ConnectComplex(nameof(connection.KnownCategorys), connection.KnownCategorys, _knowenCategorys);
        ConnectComplex(nameof(connection.PendingOrders), connection.PendingOrders, _pendingOrders);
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
    
    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools => _readySpools.Connect();

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys => _knowenCategorys.Connect();

    public IObservable<SpoolAmount> SpoolAmount { get; }

    public IObservable<SpoolPrice> CompledPrice { get; }

    public IObservable<bool> CanOrder { get; }

    public IObservable<IChangeSet<PendingOrder, EntityId>> PendingOrders => _pendingOrders.Connect();
    
    private sealed class ReconnectingSink<TData>(string name, IObservable<TData> observable, IObserver<TData> observer, ErrorDispatcher dispatcher, Action reconnect) : IDisposable
    {
        private readonly SerialDisposable _serialDisposable = new();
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

        private Simulator? _simulator;
        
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

        public void Dispose() => _serialDisposable.Dispose();
    }
}