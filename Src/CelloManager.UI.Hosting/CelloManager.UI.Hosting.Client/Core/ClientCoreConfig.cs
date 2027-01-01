using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using ColloManager.Services;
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
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Observables.Sse;

namespace CelloManager.UI.Hosting.Client.Core;

public static class ClientCoreConfig
{
    public static void Config(IServiceCollection collection, string baseAddress)
    {
        Uri baseUri = new(baseAddress, UriKind.Absolute);
        collection.AddSingleton(_ => new HttpClient { BaseAddress = baseUri, Timeout = TimeSpan.FromSeconds(10) });
        collection.AddTransient<RestApiSettings>(sp => new RestApiSettings { ContentSerializer = new SystemTextJsonContentSerializer(sp.GetRequiredService<IOptions<JsonSerializerOptions>>().Value) });
        collection.AddTransient<IEventApiConnection>(sp => GetSseService<IEventApiConnection>(sp, baseUri, "api/Events"));

        collection.AddTransient(GetRestService<ISpoolManagerApi>(baseUri, "api/spool-manager"));
        collection.AddTransient(GetRestService<ISpoolPriceManagerApi>(baseUri, "api/spool-price-manager"));
        collection.AddTransient(GetRestService<IOrderManagerApi>(baseUri, "api/order-manager"));
        collection.AddTransient(GetRestService<IOrderMailManagerApi>(baseUri, "api/order-mail-manager"));
        collection.AddTransient(GetRestService<IOrderLevelManagerApi>(baseUri, "api/order-level-manager"));
        collection.AddTransient(GetRestService<IStockHistoryManagerApi>(baseUri, "api/stock-history-manager"));
        collection.AddTransient(GetRestService<IMailTemplateManagerApi>(baseUri, "api/mail-template-manager"));
        collection.AddTransient(GetRestService<IDocumentManagerApi>(baseUri, "api/document-manager"));
        collection.AddTransient(GetRestService<IImportFileManagerApi>(baseUri, "api/import-file-manager"));
        collection.AddTransient(GetRestService<IUpdateManagerApi>(baseUri, "api/update-manager"));
        collection.AddTransient(GetRestService<IFeedbackManagerApi>(baseUri, "api/feedback-manager"));
        collection.AddTransient(GetRestService<IJobManagerApi>(baseUri, "api/job-manager"));
        collection.AddTransient(GetRestService<IDatabaseCareManagerApi>(baseUri, "api/database-care-manager"));
        collection.AddTransient(GetRestService<IHttpsManagerApi>(baseUri, "api/https-manager"));

        collection.AddSingleton<ErrorDispatcher>();
        collection.AddSingleton<IEventApi, EventApi>();
        collection.AddScoped<ISpoolManager, SpoolManagerApi>();
        collection.AddScoped<ISpoolPriceManager, SpoolPriceManagerApi>();
        collection.AddScoped<IOrderManager, OrderManagerApi>();
        collection.AddScoped<IOrderMailManager, OrderMailManagerApi>();
        collection.AddScoped<IOrderLevelManager, OrderLevelManagerApi>();
        collection.AddScoped<IStockHistoryManager, StockHistoryManagerApi>();
        collection.AddScoped<IMailTemplateManager, MailTemplateManagerApi>();
        collection.AddScoped<IDocumentManager, DocumentManagerApi>();
        collection.AddScoped<IImportFileManager, ImportFileManagerApi>();
        collection.AddScoped<IServerLogManager, ServerLogManagerApi>();
        collection.AddScoped<IUpdateManager, UpdateManagerApi>();
        collection.AddScoped<IFeedbackManager, FeedbackManagerApi>();
        collection.AddScoped<IJobManager, JobManagerApi>();
        collection.AddScoped<IDatabaseCareManager, DatabaseCareManagerApi>();
        collection.AddScoped<IHttpsManager, HttpsManagerApi>();
    }

    private static Func<IServiceProvider, TService> GetRestService<[DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicProperties
        )]
        TService>(Uri baseUri, string path)
        => sp => RestService.For<TService>(new Uri(baseUri, path).AbsoluteUri, sp.GetRequiredService<RestApiSettings>());

    private static TService GetSseService<[DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicProperties
        )]
        TService>(IServiceProvider sp, Uri baseUri, string path)
    {
        Uri url = new(baseUri, path);
        SseConnection con = new(sp.GetRequiredService<HttpClient>(), url, new SseConnectionOptions { AutoReconnect = false, ShareConnection = true });
        return SseService.For<TService>(con);
    }
}