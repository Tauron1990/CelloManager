using ColloManager.Services;
using Observables.Sse;

namespace CelloManager.UI.Hosting.Client.Core;

[Sse]
public interface IEventApiConnection
{
    [SseEvent(SsEventNames.CurrentSpools)]
    IObservable<string> CurrentSpools { get; }

    [SseEvent(SsEventNames.KnownSpools)]
    IObservable<string> KnownCategorys { get; }

    [SseEvent(SsEventNames.SpoolAmount)]
    IObservable<string> SpoolAmount { get; }

    [SseEvent(SsEventNames.CompledPrice)]
    IObservable<string> CompledPrice { get; }

    [SseEvent(SsEventNames.RollLengths)]
    IObservable<string> RollLengths { get; }

    [SseEvent(SsEventNames.CanOrder)]
    IObservable<string> CanOrder { get; }

    [SseEvent(SsEventNames.Orders)]
    IObservable<string> PendingOrders { get; }

    [SseEvent(SsEventNames.ServerLog)]
    IObservable<string> ServerLog { get; }

    [SseEvent(SsEventNames.OrderMailSettings)]
    IObservable<string> OrderMailSettings { get; }

    [SseEvent(SsEventNames.OrderLevelSettings)]
    IObservable<string> OrderLevelSettings { get; }

    [SseEvent(SsEventNames.StockHistoryFoils)]
    IObservable<string> StockHistoryFoils { get; }

    [SseEvent(SsEventNames.UndoSettings)]
    IObservable<string> UndoSettings { get; }

    [SseEvent(SsEventNames.MailTemplates)]
    IObservable<string> MailTemplates { get; }

    [SseEvent(SsEventNames.UpdateStatus)]
    IObservable<string> UpdateStatus { get; }

    [SseEvent(SsEventNames.Feedback)]
    IObservable<string> Feedback { get; }

    [SseEvent(SsEventNames.FeedbackRetention)]
    IObservable<string> FeedbackRetention { get; }

    [SseEvent(SsEventNames.Jobs)]
    IObservable<string> Jobs { get; }

    [SseEvent(SsEventNames.JobRetention)]
    IObservable<string> JobRetention { get; }

    [SseEvent(SsEventNames.JobFinishing)]
    IObservable<string> JobFinishing { get; }

    [SseEvent(SsEventNames.JobConsumption)]
    IObservable<string> JobConsumption { get; }

    [SseEvent(SsEventNames.DatabaseCare)]
    IObservable<string> DatabaseCare { get; }

    [SseEvent(SsEventNames.HttpsStatus)]
    IObservable<string> HttpsStatus { get; }

    [SseEvent(nameof(EventTick))]
    IObservable<string> EventTick { get; }
}