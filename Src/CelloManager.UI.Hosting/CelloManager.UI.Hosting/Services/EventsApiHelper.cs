using System.Net.ServerSentEvents;
using System.Reactive;
using System.Reactive.Linq;
using System.Text.Json;
using System.Threading.Channels;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Feedback;
using CelloManager.Core.Logic.Https;
using ColloManager.Services;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Logic.Updates;
using DynamicData;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using ReactiveUI.Primitives.Extensions.Reactive;

namespace CelloManager.UI.Hosting.Services;

public sealed class EventsApiHelper(
    IOptions<JsonOptions> jsonOptions,
    ISpoolManager spoolManager,
    ISpoolPriceManager spoolPriceManager,
    IOrderManager orderManager,
    IOrderMailManager orderMailManager,
    IOrderLevelManager orderLevelManager,
    IStockHistoryManager stockHistoryManager,
    IMailTemplateManager mailTemplateManager,
    IServerLogManager serverLogManager,
    IUpdateManager updateManager,
    FeedbackRepository feedbackRepository,
    FeedbackRetentionStore feedbackRetentionStore,
    IJobManager jobManager,
    IDatabaseCareManager databaseCareManager,
    HttpsServer httpsServer,
    IHostApplicationLifetime lifetime)
{
    private readonly JsonSerializerOptions _options = jsonOptions.Value.SerializerOptions;

    private IResult NewChannel(CancellationToken cancellationToken, params IObservable<SseItem<string>>[] sources)
    {
        var channel = Channel.CreateBounded<SseItem<string>>(new BoundedChannelOptions(10_000)
                                                             {
                                                                 FullMode = BoundedChannelFullMode.Wait,
                                                             });
        IDisposable subscription =
            Observable.Merge(sources)
                      .Merge(CreateTimer())
                      .SelectAsync(async data =>
                                   {
                                       await channel.Writer.WriteAsync(data, cancellationToken).ConfigureAwait(false);
                                       return Unit.Default;
                                   })
                      .CatchAndReturn<Unit, OperationCanceledException>(_ => Unit.Default)
                      .CatchAndReturn<Unit, TaskCanceledException>(_ => Unit.Default)
                      .CatchAndReturn<Unit, ObjectDisposedException>(_ => Unit.Default)
                      .Subscribe(_ => { }, ex => channel.Writer.TryComplete(ex));

        cancellationToken.Register(sub => ((IDisposable)sub!).Dispose(), subscription);
        cancellationToken.Register(chan => ((Channel<SseItem<string>>)chan!).Writer.TryComplete(), channel);

        // Kestrel waits for open requests during the shutdown, so the stream has to end by itself.
        CancellationTokenRegistration stopping = lifetime.ApplicationStopping.Register(() =>
                                                                                       {
                                                                                           subscription.Dispose();
                                                                                           channel.Writer.TryComplete();
                                                                                       });
        cancellationToken.Register(() => stopping.Dispose());

        return Results.ServerSentEvents(channel.Reader.ReadAllAsync(cancellationToken));

        IObservable<SseItem<string>> CreateTimer()
        {
            return Observable.Timer(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10))
                             .Select(l =>
                                     {
                                         string data = JsonSerializer.Serialize(new EventTick(TimeSpan.FromTicks(l), DateTimeOffset.UtcNow), _options);
                                         return new SseItem<string>(data, nameof(EventTick));
                                     });
        }
    }

    private IObservable<SseItem<string>> SerializeC<TItem>(IObservable<TItem> itemSource, string eventName) => from item in itemSource
                                                                                                               let data = JsonSerializer.Serialize(item, _options)
                                                                                                               select new SseItem<string>(data, eventName);

    private IObservable<SseItem<string>> SerializeChangeSet<TItem, TId>(IObservable<IChangeSet<TItem, TId>> changeSet, string eventName)
        where TItem : notnull
        where TId : notnull
        => from shanges in changeSet
           let data = JsonSerializer.Serialize(shanges.ToArray(), _options)
           select new SseItem<string>(data, eventName);

    public IResult GetServerEvents(CancellationToken cancellationToken)
    {
        return NewChannel(cancellationToken,
            SerializeChangeSet(spoolManager.CurrentSpools.Transform(model => model.Data), SsEventNames.CurrentSpools),
            SerializeChangeSet(spoolManager.KnowenCategorys, SsEventNames.KnownSpools),
            SerializeC(spoolManager.Count, SsEventNames.SpoolAmount),
            SerializeC(spoolPriceManager.CompledPrice, SsEventNames.CompledPrice),
            SerializeC(spoolPriceManager.RollLengths, SsEventNames.RollLengths),
            SerializeChangeSet(orderManager.Orders, SsEventNames.Orders),
            SerializeC(orderManager.CanOrder, SsEventNames.CanOrder),
            SerializeChangeSet(serverLogManager.Entries, SsEventNames.ServerLog),
            SerializeC(orderMailManager.Settings, SsEventNames.OrderMailSettings),
            SerializeC(orderLevelManager.Settings, SsEventNames.OrderLevelSettings),
            SerializeChangeSet(stockHistoryManager.Foils, SsEventNames.StockHistoryFoils),
            SerializeC(stockHistoryManager.Settings, SsEventNames.UndoSettings),
            SerializeC(mailTemplateManager.Templates, SsEventNames.MailTemplates),
            SerializeC(updateManager.Status, SsEventNames.UpdateStatus),
            SerializeChangeSet(feedbackRepository.Entries, SsEventNames.Feedback),
            SerializeC(feedbackRetentionStore.Retention, SsEventNames.FeedbackRetention),
            SerializeC(jobManager.Jobs, SsEventNames.Jobs),
            SerializeC(jobManager.Retention, SsEventNames.JobRetention),
            SerializeC(jobManager.Finishing, SsEventNames.JobFinishing),
            SerializeC(jobManager.Consumption, SsEventNames.JobConsumption),
            SerializeC(databaseCareManager.Status, SsEventNames.DatabaseCare),
            SerializeC(httpsServer.Status, SsEventNames.HttpsStatus));
    }
}