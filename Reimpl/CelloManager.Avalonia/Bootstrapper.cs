using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia;
using CelloManager.Data;
using CelloManager.Views;
using Meziantou.Framework;
using QuestPDF;
using QuestPDF.Infrastructure;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Primitives.ObservableEvents;
using ReactiveUI.Reactive.Builder;
using Serilog;

namespace CelloManager;

public static class Bootstrapper
{
    #pragma warning disable S2223
    internal static DataOperationManager? DataOperationManager;
    #pragma warning restore S2223

    private static Task StartupTask { get; set; } = Task.CompletedTask;
    private static readonly Guid AppId = new(0x2253D78A, 0x24CC, 0x45E6, 0x94, 0x67, 0x4, 0xDE, 0x8, 0x6D, 0x95, 0x5A) /* 2253D78A-24CC-45E6-9467-04DE086D955A */;
    
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static async Task StartApp(string[] args)
    {
        using SingleInstance singleInstance = new(AppId);

        if (singleInstance.StartApplication())
        {
            try
            {
                Settings.License = LicenseType.Community;
                
                ServiceHost.Build(args);
                StartupTask = ServiceHost.StartAsync();

                singleInstance.Events().NewInstance.Subscribe(_ => ServiceHost.NewInstance());
                
                BuildAvaloniaApp()
                   .StartWithClassicDesktopLifetime(args);
            }
            finally
            {
                await StopAfterStartupAsync(
                        StartupTask,
                        () => DataOperationManager?.Shutdown() ?? Task.CompletedTask,
                        ServiceHost.DisposeAsync)
                   .ConfigureAwait(false);
            }
        }
        else
        {
            singleInstance.NotifyFirstInstance(args);
        }
    }

    private static async Task StopAfterStartupAsync(Task startupTask, Func<Task> drainDataOperations, Func<ValueTask> disposeHost)
    {
        try
        {
            try
            {
                await startupTask.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                Log.Error(exception, "Application startup failed");
                if (Debugger.IsAttached)
                {
                    Debugger.Break();
                }
            }

            await drainDataOperations().ConfigureAwait(false);
        }
        finally
        {
            await disposeHost().ConfigureAwait(false);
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