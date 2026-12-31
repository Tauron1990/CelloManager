using CelloManager.UI.Layout;
using CelloManager.UI.ViewModels;
using CelloManager.UI.ViewModels.Foil;
using CelloManager.UI.ViewModels.Logging;
using CelloManager.UI.ViewModels.Theme;
using CelloManager.UI.ViewModels.Updates;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Reactive.Builder;

namespace CelloManager.UI;

public static class CelloManagerUI
{
    public static void Register(IServiceCollection collection)
    {
        collection.AddSingleton(SetupReactiveUI());
        collection.AddSingleton(sp => sp.GetRequiredService<IReactiveUIInstance>().MainThreadScheduler!);
        collection.AddSingleton<LayoutData>();
        collection.AddSingleton<ClientMessageLog>();
        collection.AddSingleton<InventoryImportSignal>();

        collection.AddCascadingValue(sp => new CascadingValueSource<LayoutData>(sp.GetRequiredService<LayoutData>(), true));

        collection.AddScoped<DashboardViewModel>();
        collection.AddScoped<FoilsViewerViewModel>();
        collection.AddScoped<FoilTotalValueViewModel>();
        collection.AddScoped<FoilEditorViewModel>();
        collection.AddScoped<PriceEditorViewModel>();
        collection.AddScoped<ImportFileBrowserViewModel>();
        collection.AddScoped<DataTransferViewModel>();
        collection.AddScoped<OrdersViewModel>();
        collection.AddScoped<OrderMailViewModel>();
        collection.AddScoped<OrderMailSettingsViewModel>();
        collection.AddScoped<OptionsViewModel>();
        collection.AddScoped<ThemeViewModel>();
        collection.AddScoped<MessagesViewModel>();
        collection.AddScoped<UpdateViewModel>();
        collection.AddScoped<UpdateNoticeViewModel>();
        collection.AddScoped<IPageReloader, PageReloader>();
    }

    private static IReactiveUIInstance SetupReactiveUI()
    {
        ReactiveUIBuilder builder = RxAppBuilder.CreateReactiveUIBuilder();

        return builder.WithBlazorWasm().BuildApp();
    }
}