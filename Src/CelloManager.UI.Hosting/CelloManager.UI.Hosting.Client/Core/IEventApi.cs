using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Logic.Updates;
using DynamicData;

namespace CelloManager.UI.Hosting.Client.Core;

public interface IEventApi
{
    IObservable<IChangeSet<SpoolData, EntityId>> CurrentSpools { get; }

    IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnownCategorys { get; }

    IObservable<SpoolAmount> SpoolAmount { get; }

    IObservable<SpoolPrice> CompledPrice { get; }

    /// <summary>The lengths of the rolls by category; the last list stays during an interruption.</summary>
    IObservable<RollLengthList> RollLengths { get; }

    IObservable<bool> CanOrder { get; }

    IObservable<IChangeSet<PendingOrder, EntityId>> PendingOrders { get; }

    IObservable<IChangeSet<LogEntry, EntityId>> ServerLog { get; }

    IObservable<OrderMailSettings> OrderMailSettings { get; }

    IObservable<OrderLevelSettings> OrderLevelSettings { get; }

    IObservable<IChangeSet<StockHistoryFoil, EntityId>> StockHistoryFoils { get; }

    IObservable<UndoSettings> UndoSettings { get; }

    IObservable<MailTemplateList> MailTemplates { get; }

    IObservable<UpdateStatus> UpdateStatus { get; }

    IObservable<IChangeSet<FeedbackEntry, EntityId>> Feedback { get; }

    IObservable<FeedbackRetention> FeedbackRetention { get; }

    /// <summary>The open jobs. They stay unchanged while the connection is lost.</summary>
    IObservable<JobList> Jobs { get; }

    IObservable<JobRetention> JobRetention { get; }

    /// <summary>The types of finishing that can be selected for a part; the last list stays during an interruption.</summary>
    IObservable<FinishingList> JobFinishing { get; }

    /// <summary>The surcharge for waste; the last one stays during an interruption.</summary>
    IObservable<ConsumptionSettings> JobConsumption { get; }

    IObservable<DatabaseCareStatus> DatabaseCare { get; }

    IObservable<HttpsStatus> HttpsStatus { get; }
}