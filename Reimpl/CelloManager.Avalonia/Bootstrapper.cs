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
using Serilog;

namespace CelloManager;

public static class Bootstrapper
{
    #pragma warning disable S2223
    internal static DataOperationManager? DataOperationManager;
    #pragma warning restore S2223

    private static Task StartupTask { get; set; } = Task.CompletedTask;

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static async Task StartApp(string[] args)
    {
        try
        {
            Settings.License = LicenseType.Community;
            ServiceHost.Build(args);
            StartupTask = ServiceHost.StartAsync();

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