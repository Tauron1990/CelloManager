using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Logic.Updates;
using DynamicData;
using Microsoft.Extensions.Options;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Hosting.Client.Core;

[Disposable]
public sealed partial class EventApi : IEventApi
{
    private const int MaxDelaySeconds = 30;

    // The server sends an EventTick every ten seconds, so a longer silence means that the connection is dead.
    private static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(30);

    private readonly ReplaySubject<bool> _canOrder = new(1);
    private readonly ReplaySubject<SpoolPrice> _compledPrice = new(1);
    private readonly ReplaySubject<SpoolAmount> _spoolAmount = new(1);
    private readonly ReplaySubject<OrderMailSettings> _orderMailSettings = new(1);
    private readonly ReplaySubject<OrderLevelSettings> _orderLevelSettings = new(1);
    private readonly ReplaySubject<UndoSettings> _undoSettings = new(1);
    private readonly ReplaySubject<MailTemplateList> _mailTemplates = new(1);
    private readonly ReplaySubject<UpdateStatus> _updateStatus = new(1);
    private readonly ReplaySubject<FeedbackRetention> _feedbackRetention = new(1);
    private readonly ReplaySubject<JobList> _jobs = new(1);
    private readonly ReplaySubject<JobRetention> _jobRetention = new(1);
    private readonly ReplaySubject<FinishingList> _jobFinishing = new(1);
    private readonly ReplaySubject<ConsumptionSettings> _jobConsumption = new(1);
    private readonly ReplaySubject<RollLengthList> _rollLengths = new(1);
    private readonly ReplaySubject<DatabaseCareStatus> _databaseCare = new(1);
    private readonly ReplaySubject<HttpsStatus> _httpsStatus = new(1);
    private readonly JsonSerializerOptions _json;
    private readonly IScheduler _scheduler;
    private int _failedAttempts;
    private readonly ErrorDispatcher _dispatcher;
    private readonly IntermediateCache<SpoolCategory, SpoolCategory> _knowenCategorys = new();
    private readonly IntermediateCache<PendingOrder, EntityId> _pendingOrders = new();
    private readonly IntermediateCache<SpoolData, EntityId> _readySpools = new();
    private readonly IntermediateCache<LogEntry, EntityId> _serverLog = new();
    private readonly IntermediateCache<StockHistoryFoil, EntityId> _stockHistoryFoils = new();
    private readonly IntermediateCache<FeedbackEntry, EntityId> _feedback = new();

    [Dispose] private readonly CompositeDisposable _subscriptions = new();

    public EventApi(IEventApiConnection connection, ErrorDispatcher dispatcher, IOptions<JsonSerializerOptions> options, IScheduler? scheduler = null)
    {
        _dispatcher = dispatcher;
        _json = options.Value;
        _scheduler = scheduler ?? Scheduler.Default;

        IObservable<Action>[] streams =
        [
            ReadValue(connection.SpoolAmount, _spoolAmount),
            ReadValue(connection.CompledPrice, _compledPrice),
            ReadValue(connection.RollLengths, _rollLengths),
            ReadValue(connection.CanOrder, _canOrder),
            ReadChanges(connection.CurrentSpools, _readySpools),
            ReadChanges(connection.KnownCategorys, _knowenCategorys),
            ReadChanges(connection.PendingOrders, _pendingOrders),
            ReadChanges(connection.ServerLog, _serverLog),
            ReadValue(connection.OrderMailSettings, _orderMailSettings),
            ReadValue(connection.OrderLevelSettings, _orderLevelSettings),
            ReadChanges(connection.StockHistoryFoils, _stockHistoryFoils),
            ReadValue(connection.UndoSettings, _undoSettings),
            ReadValue(connection.MailTemplates, _mailTemplates),
            ReadValue(connection.UpdateStatus, _updateStatus),
            ReadChanges(connection.Feedback, _feedback),
            ReadValue(connection.FeedbackRetention, _feedbackRetention),
            ReadValue(connection.Jobs, _jobs),
            ReadValue(connection.JobRetention, _jobRetention),
            ReadValue(connection.JobFinishing, _jobFinishing),
            ReadValue(connection.JobConsumption, _jobConsumption),
            ReadValue(connection.DatabaseCare, _databaseCare),
            ReadValue(connection.HttpsStatus, _httpsStatus),
            connection.EventTick.Select(_ => (Action)(() => { })),
        ];

        Observable.Defer(() => OpenSession(streams))
                  .RetryWhen(errors => errors.SelectMany(_ => WaitForNextAttempt()))
                  .Subscribe()
                  .DisposeWith(_subscriptions);
    }

    public IObservable<IChangeSet<SpoolData, EntityId>> CurrentSpools => _readySpools.Connect();

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys => _knowenCategorys.Connect();

    public IObservable<SpoolAmount> SpoolAmount => _spoolAmount.AsObservable();

    public IObservable<SpoolPrice> CompledPrice => _compledPrice.AsObservable();

    public IObservable<RollLengthList> RollLengths => _rollLengths.AsObservable();

    public IObservable<bool> CanOrder => _canOrder.AsObservable();

    public IObservable<IChangeSet<PendingOrder, EntityId>> PendingOrders => _pendingOrders.Connect();

    public IObservable<IChangeSet<LogEntry, EntityId>> ServerLog => _serverLog.Connect();

    public IObservable<OrderMailSettings> OrderMailSettings => _orderMailSettings.AsObservable();

    public IObservable<OrderLevelSettings> OrderLevelSettings => _orderLevelSettings.AsObservable();

    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> StockHistoryFoils => _stockHistoryFoils.Connect();

    public IObservable<UndoSettings> UndoSettings => _undoSettings.AsObservable();

    public IObservable<MailTemplateList> MailTemplates => _mailTemplates.AsObservable();

    public IObservable<UpdateStatus> UpdateStatus => _updateStatus.AsObservable();

    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Feedback => _feedback.Connect();

    public IObservable<FeedbackRetention> FeedbackRetention => _feedbackRetention.AsObservable();

    public IObservable<JobList> Jobs => _jobs.AsObservable();

    public IObservable<JobRetention> JobRetention => _jobRetention.AsObservable();

    public IObservable<FinishingList> JobFinishing => _jobFinishing.AsObservable();

    public IObservable<ConsumptionSettings> JobConsumption => _jobConsumption.AsObservable();

    public IObservable<DatabaseCareStatus> DatabaseCare => _databaseCare.AsObservable();

    public IObservable<HttpsStatus> HttpsStatus => _httpsStatus.AsObservable();

    private void ClearCollections()
    {
        _readySpools.Clear();
        _knowenCategorys.Clear();
        _pendingOrders.Clear();
        _serverLog.Clear();
        _stockHistoryFoils.Clear();
        _feedback.Clear();
    }

    /// <summary>
    ///     Subscribes all streams together, because they share one connection and the server sends the current state only at its
    ///     beginning. The first interrupted stream ends the session and with it the subscriptions of all others.
    /// </summary>
    private IObservable<Unit> OpenSession(IEnumerable<IObservable<Action>> streams)
    {
        var isRestored = false;

        return streams.Select(stream => stream.Concat(Observable.Throw<Action>(new InvalidOperationException("The event stream ended."))))
                      .Merge()
                      .Timeout(SilenceLimit, _scheduler)
                      .Do(apply =>
                          {
                              if(!isRestored)
                              {
                                  isRestored = true;
                                  _failedAttempts = 0;
                                  ClearCollections();
                              }

                              apply();
                          })
                      .Select(_ => Unit.Default);
    }

    private IObservable<long> WaitForNextAttempt()
    {
        if(_failedAttempts == 0)
        {
            _dispatcher.Send(new ErrorMessage("Verbindung", "Die Verbindung zum Server ist unterbrochen und wird automatisch wiederhergestellt.", LogSeverity.Warning));
        }

        double seconds = Math.Min(Math.Pow(2, _failedAttempts), MaxDelaySeconds);
        _failedAttempts++;
        return Observable.Timer(TimeSpan.FromSeconds(seconds), _scheduler);
    }

    private IObservable<Action> ReadValue<TType>(IObservable<string> source, IObserver<TType> target)
        => source.Select(data => Read<TType>(data, target.OnNext));

    private IObservable<Action> ReadChanges<TData, TId>(IObservable<string> source, IntermediateCache<TData, TId> cache)
        where TId : notnull
        where TData : notnull
        => source.Select(data => Read<Change<TData, TId>[]>(data, changes => cache.Edit(e => e.Clone(new ChangeSet<TData, TId>(changes)))));

    // A new connection would deliver the same invalid payload again, so it is reported and skipped.
    private Action Read<TType>(string data, Action<TType> apply)
        => () =>
           {
               try
               {
                   var typeInfo = (JsonTypeInfo<TType>)_json.GetTypeInfo(typeof(TType));
                   apply(JsonSerializer.Deserialize(data, typeInfo) ?? throw new JsonException("The SSE payload was deserialized to null."));
               }
               catch (Exception error)
               {
                   _dispatcher.Send(error);
               }
           };
}