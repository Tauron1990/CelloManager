using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using ColloManager_Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Logic.Updates;
using ColloManager.Services.Serialization;
using DynamicData;

namespace ColloManager.Services;

[JsonSerializable(typeof(ExportResult))]
[JsonSerializable(typeof(ErrorMessage))]
[JsonSerializable(typeof(OldValidateNameRequest))]
[JsonSerializable(typeof(ValidateNameRequest))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(SpoolData))]
[JsonSerializable(typeof(SpoolData[]))]
[JsonSerializable(typeof(OrderedSpoolList))]
[JsonSerializable(typeof(ImmutableList<OrderedSpoolList>))]
[JsonSerializable(typeof(EventTick))]
[JsonSerializable(typeof(UpdateSpoolRequest))]
[JsonSerializable(typeof(PriceDefinition))]
[JsonSerializable(typeof(RollLengthList))]
[JsonSerializable(typeof(InventoryData))]
[JsonSerializable(typeof(ImportFolderContent))]
[JsonSerializable(typeof(CompledOrderRequest))]
[JsonSerializable(typeof(PendingOrder))]
[JsonSerializable(typeof(PlaceCustomOrderRequest))]
[JsonSerializable(typeof(ImmutableList<OrderPosition>))]
[JsonSerializable(typeof(OrderMailSettings))]
[JsonSerializable(typeof(OrderLevelSettings))]
[JsonSerializable(typeof(UndoSettings))]
[JsonSerializable(typeof(StockMovementPage))]
[JsonSerializable(typeof(ImmutableList<StockCorrection>))]
[JsonSerializable(typeof(Change<StockHistoryFoil, EntityId>[]))]
[JsonSerializable(typeof(OrderMail))]
[JsonSerializable(typeof(StoredMailTemplates))]
[JsonSerializable(typeof(MailTemplateList))]
[JsonSerializable(typeof(MailTemplate))]
[JsonSerializable(typeof(CreateMailRequest))]
[JsonSerializable(typeof(MailPreview))]
[JsonSerializable(typeof(PdfFile))]
[JsonSerializable(typeof(FeedbackRetention))]
[JsonSerializable(typeof(DatabaseCareStatus))]
[JsonSerializable(typeof(FeedbackAccess))]
[JsonSerializable(typeof(FeedbackContext))]
[JsonSerializable(typeof(FeedbackSubmission))]
[JsonSerializable(typeof(FeedbackUpdateRequest))]
[JsonSerializable(typeof(Change<FeedbackEntry, EntityId>[]))]
[JsonSerializable(typeof(JobList))]
[JsonSerializable(typeof(CompletedJobs))]
[JsonSerializable(typeof(SaveJobRequest))]
[JsonSerializable(typeof(JobResult))]
[JsonSerializable(typeof(JobRetention))]
[JsonSerializable(typeof(FinishingList))]
[JsonSerializable(typeof(ConsumptionSettings))]
[JsonSerializable(typeof(UpdateStatus))]
[JsonSerializable(typeof(HttpsStatus))]
[JsonSerializable(typeof(HttpsInput))]
[JsonSerializable(typeof(HttpsResult))]
[JsonSerializable(typeof(Change<SpoolData, EntityId>[]))]
[JsonSerializable(typeof(Change<SpoolCategory, SpoolCategory>[]))]
[JsonSerializable(typeof(Change<PendingOrder, EntityId>[]))]
[JsonSerializable(typeof(Change<LogEntry, EntityId>[]))]
[JsonSerializable(typeof(SpoolAmount))]
[JsonSerializable(typeof(SpoolPrice))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(double))]
public sealed partial class SerializerContext : JsonSerializerContext
{
    public static SerializerContext Instance { get; }
        = new(new JsonSerializerOptions
              {
                  WriteIndented = true,
                  Converters = { new VogenTypesFactory(), new ChangeJsonConverterFactory() },
              });
}