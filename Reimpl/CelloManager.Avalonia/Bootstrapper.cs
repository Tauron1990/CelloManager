using System;
using System.Threading.Tasks;
using Avalonia;
using CelloManager.Data;
using CelloManager.Views;
using QuestPDF;
using QuestPDF.Infrastructure;
using ReactiveUI.Avalonia.Reactive.Splat;
using ReactiveUI.Reactive.Builder;

namespace CelloManager;

public static class Bootstrapper
{
    internal static DataOperationManager? DataOperationManager;
    
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static async ValueTask StartApp(string[] args)
    {
        Settings.License = LicenseType.Community;
        BuildAvaloniaApp()
           .StartWithClassicDesktopLifetime(args);

        if (DataOperationManager is not null)
        {
            await DataOperationManager.Shutdown().ConfigureAwait(false);
        }

        await ServiceProvider.DisposeAsync().ConfigureAwait(false);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    private static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
                     .UsePlatformDetect()
                     .UseReactiveUIWithMicrosoftDependencyResolver(
                          ServiceProvider.Config, 
                          ServiceProvider.SetServiceProvider!,
                          b =>
                          {
                              b.WithViewModule<MainViewModule>();
                          });

    internal static readonly AppServiceProvider ServiceProvider = new();
}