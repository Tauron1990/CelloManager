using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using CelloManager.Data;
using CelloManager.Views;
using QuestPDF;
using QuestPDF.Infrastructure;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive.Builder;

namespace CelloManager;

public static class Bootstrapper
{
    #pragma warning disable S2223
    internal static DataOperationManager? DataOperationManager;
    #pragma warning restore S2223
    
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static async Task StartApp(string[] args)
    {
        try
        {
            Settings.License = LicenseType.Community;
            _ = ServiceHost.Run(args);
        
            BuildAvaloniaApp()
               .StartWithClassicDesktopLifetime(args);

            if (DataOperationManager is not null)
            {
                await DataOperationManager.Shutdown().ConfigureAwait(false);
            }

            await ServiceHost.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception e)
        {
            if (Debugger.IsAttached)
            {
                Console.WriteLine(e);
                Debugger.Break();
            }
            throw;
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    private static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(ServiceHost.Activate<App>)
                     .UsePlatformDetect()
                     .UseReactiveUI(b =>
                                    {
                                        b.CurrentMutable.Register<IViewLocator>(() => new DefaultViewLocator());
                                        b.WithViewModule<MainViewModule>();
                                    });

    internal static readonly AppServiceHost ServiceHost = new();
}