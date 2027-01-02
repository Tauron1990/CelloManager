using CelloManager.Core.Data;
using CelloManager.Core.Logic.Databases;
using CelloManager.Core.Logic.Feedback;
using CelloManager.Core.Logic.Foil;
using CelloManager.Core.Logic.Foil.Documents;
using CelloManager.Core.Logic.Jobs;
using CelloManager.Core.Logic.Logging;
using CelloManager.Core.Logic.Mails;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic;

public static class LogicModule
{
    public static void Config(IServiceCollection services, IEnumerable<string?>? importDirectories = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        services
           .AddSingleton<FeedbackRetentionStore>()
           .AddSingleton<FeedbackCleanUp>()
           .AddSingleton<JobRetentionStore>()
           .AddSingleton<JobFinishingStore>()
           .AddSingleton<JobConsumptionStore>()
           .AddSingleton<JobCleanUp>()
           .AddSingleton<IJobManager, JobManager>()
           .AddScoped<IFeedbackManager, FeedbackManager>()
           .AddHostedService<RepositoryStartUp>()
           .AddSingleton(provider => new DatabaseCareManager(
                                 provider.GetServices<ServerDatabase>(),
                                 provider.GetRequiredService<BackgroundWork>(),
                                 FolderSpace.Measure,
                                 provider.GetRequiredService<ILogger<DatabaseCareManager>>()))
           .AddSingleton<IDatabaseCareManager>(provider => provider.GetRequiredService<DatabaseCareManager>())
           .AddSingleton(new ImportFileResolver(importDirectories))
           .AddSingleton<ServerLogManager>()
           .AddSingleton<IServerLogManager>(provider => provider.GetRequiredService<ServerLogManager>())
           .AddSingleton<IImportFileManager, ImportFileManager>()
           .AddSingleton<IOrderManager, OrderManager>()
           .AddSingleton<IOrderLevelManager, OrderLevelManager>()
           .AddSingleton<IStockHistoryManager, StockHistoryManager>()
           .AddSingleton<IOrderMailManager, OrderMailManager>()
           .AddSingleton<IMailTemplateManager, MailTemplateManager>()
           .AddSingleton<IDocumentManager, DocumentManager>()
           .AddSingleton<ISpoolManager, SpoolManager>()
           .AddSingleton<ISpoolPriceManager, SpoolPriceManager>();
    }
}