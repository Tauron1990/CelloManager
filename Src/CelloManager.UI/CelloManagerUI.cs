using CelloManager.UI.Layout;
using CelloManager.UI.ViewModels;
using CelloManager.UI.ViewModels.Databases;
using CelloManager.UI.ViewModels.Feedback;
using CelloManager.UI.ViewModels.Foil;
using CelloManager.UI.ViewModels.Https;
using CelloManager.UI.ViewModels.Jobs;
using CelloManager.UI.ViewModels.Logging;
using CelloManager.UI.ViewModels.Mails;
using CelloManager.UI.ViewModels.Theme;
using CelloManager.UI.ViewModels.Updates;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReactiveUI.Reactive.Builder;

namespace CelloManager.UI;

public static class CelloManagerUI
{
    public static void Register(IServiceCollection collection)
    {
        collection.AddSingleton(SetupReactiveUI());
        collection.AddSingleton(sp => sp.GetRequiredService<IReactiveUIInstance>().MainThreadScheduler!);

        // The host runs the user interfaces of many browsers, so whatever belongs to one of them must be scoped.
        collection.AddScoped<LayoutData>();
        collection.AddScoped<ClientMessageLog>();
        collection.AddScoped<InventoryImportSignal>();

        collection.AddCascadingValue(sp => new CascadingValueSource<LayoutData>(sp.GetRequiredService<LayoutData>(), true));

        collection.AddScoped<DashboardViewModel>();
        collection.AddScoped<FoilsViewerViewModel>();
        collection.AddScoped<FoilTotalValueViewModel>();
        collection.AddScoped<StockCorrectionViewModel>();
        collection.AddScoped<StockHistoryViewModel>();
        collection.AddScoped<FoilEditorViewModel>();
        collection.AddScoped<PriceEditorViewModel>();
        collection.AddScoped<ImportFileBrowserViewModel>();
        collection.AddScoped<DataTransferViewModel>();
        collection.AddScoped<OrdersViewModel>();
        collection.AddScoped<OrderMailViewModel>();
        collection.AddScoped<OrderLevelSettingsViewModel>();
        collection.AddScoped<UndoSettingsViewModel>();
        collection.AddScoped<OrderMailSettingsViewModel>();
        collection.AddScoped<MailTemplatesViewModel>();
        collection.AddScoped<PdfDownloadViewModel>();
        collection.AddScoped<OptionsViewModel>();
        collection.AddScoped<ThemeViewModel>();
        collection.AddScoped<MessagesViewModel>();
        collection.AddScoped<FeedbackMenuViewModel>();
        collection.AddScoped<FeedbackListViewModel>();
        collection.AddScoped<FeedbackRetentionViewModel>();
        collection.AddScoped<JobsViewModel>();
        collection.AddScoped<CompletedJobsViewModel>();
        collection.AddScoped<JobRetentionViewModel>();
        collection.AddScoped<JobFinishingViewModel>();
        collection.AddScoped<JobConsumptionViewModel>();
        collection.AddScoped<DatabaseCareViewModel>();
        collection.AddScoped<HttpsViewModel>();
        collection.AddScoped<HttpsNoticeViewModel>();
        collection.AddScoped<UpdateViewModel>();
        collection.AddScoped<UpdateNoticeViewModel>();
        collection.AddScoped<IPageReloader, PageReloader>();
        collection.AddScoped<IBrowserTimeZone, BrowserTimeZone>();
        collection.AddScoped<IBrowserFeatures, BrowserFeatures>();

        // The browser has none.
        collection.TryAddSingleton(TimeProvider.System);
    }

    private static IReactiveUIInstance SetupReactiveUI()
    {
        ReactiveUIBuilder builder = RxAppBuilder.CreateReactiveUIBuilder();

        return (OperatingSystem.IsBrowser() ? builder.WithBlazorWasm() : builder.WithBlazor()).BuildApp();
    }
}