using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using CelloManager.Core.Data;
using CelloManager.Data;
using CelloManager.ViewModels;
using CelloManager.Views;
using CelloManager.Views.Controls;
using Material.Dialog;
using Material.Dialog.Icons;
using Material.Dialog.Interfaces;
using Microsoft.Extensions.Logging;

namespace CelloManager;

public sealed class App(
    DataOperationManager dataOperationManager,
    MainWindowViewModel mainWindowViewModel,
    MainWindowProvider provider,
    StartUpTask startUpTask,
    ErrorDispatcher errorDispatcher,
    ILogger<App> logger) : Application
{
    private FatalErrorCoordinator? _fatalErrorCoordinator;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        try
        {
            #pragma warning disable S2696 //Need for Disposing
            Bootstrapper.DataOperationManager = dataOperationManager;
            #pragma warning restore S2696
            
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                MainWindow mainWindow = new()
                                        {
                                            ViewModel = mainWindowViewModel,
                                        };
                desktop.MainWindow = mainWindow;
                provider.SetMainWindow(mainWindow);

                FatalErrorCoordinator fatalErrorCoordinator = new(
                    DispatchToUiThreadAsync,
                    mainWindowViewModel.StopOrdinaryErrorDialogsAsync,
                    () => WaitForOwnerToOpenAsync(mainWindow),
                    (exception, isStartupFailure) => ShowFatalErrorDialogAsync(mainWindow, exception, isStartupFailure),
                    () => desktop.Shutdown(),
                    logger);
                _fatalErrorCoordinator = fatalErrorCoordinator;
                mainWindow.Closed += (_, _) =>
                {
                    if (!fatalErrorCoordinator.IsStarted && !errorDispatcher.FatalError.IsCompleted)
                    {
                        desktop.Shutdown();
                    }
                };

                startUpTask.StartupFailureHandler = exception => ShowStartupFailureAsync(mainWindow, desktop, exception);
                _ = ObserveFatalErrorAsync(fatalErrorCoordinator);
            }

            base.OnFrameworkInitializationCompleted();
        }
        catch (Exception e)
        {
            if (Debugger.IsAttached)
            {
                Console.WriteLine(ToString(e, new StringBuilder()));
                Debugger.Break();
            }
            else
            {
                File.WriteAllText("crash.txt", ToString(e, new StringBuilder()));
            }

            throw;
        }
    }

    private Task ShowStartupFailureAsync(MainWindow owner, IClassicDesktopStyleApplicationLifetime desktop, Exception exception)
        => ShowFatalErrorAsync(owner, desktop, exception, isStartupFailure: true);

    private Task ShowFatalErrorAsync(MainWindow owner, IClassicDesktopStyleApplicationLifetime desktop, Exception exception, bool isStartupFailure)
        => _fatalErrorCoordinator?.RequestAsync(exception, isStartupFailure)
           ?? ShutdownWhenCoordinatorIsUnavailableAsync(owner, desktop, exception);

    private Task ShutdownWhenCoordinatorIsUnavailableAsync(MainWindow owner, IClassicDesktopStyleApplicationLifetime desktop, Exception exception)
    {
        logger.LogError(exception, "Fatal error occurred before the fatal-error coordinator was initialized; owner visible: {OwnerIsVisible}", owner.IsVisible);
        desktop.Shutdown();
        return Task.CompletedTask;
    }

    private async Task ObserveFatalErrorAsync(FatalErrorCoordinator fatalErrorCoordinator)
    {
        try
        {
            Exception exception = await errorDispatcher.FatalError.ConfigureAwait(false);
            await fatalErrorCoordinator.RequestAsync(exception, isStartupFailure: false).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            fatalErrorCoordinator.ShutdownAfterDispatcherFailure(exception);
        }
    }

    private static async Task ShowFatalErrorDialogAsync(MainWindow owner, Exception exception, bool isStartupFailure)
    {
        IDialogWindow<DialogResult> errorDialog = DialogHelper.CreateCustomDialog(
            new CustomDialogBuilderParams()
            {
                ContentHeader = isStartupFailure ? "Start fehlgeschlagen" : "Schwerwiegender Fehler",
                Content = new ErrorView(exception, isStartupFailure),
                Borderless = true,
                DialogHeaderIcon = DialogIconKind.Error,
                DialogButtons = [new DialogButton { Content = "Beenden" }],
            });

        await errorDialog.ShowDialog(owner).ConfigureAwait(true);
    }

    private static Task DispatchToUiThreadAsync(Func<Task> action)
        => Dispatcher.UIThread.CheckAccess() ? action() : Dispatcher.UIThread.InvokeAsync(action);

    private static Task<bool> WaitForOwnerToOpenAsync(MainWindow owner)
    {
        if (owner.IsVisible)
        {
            return Task.FromResult(true);
        }

        TaskCompletionSource<bool> ownerReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler openedHandler = (_, _) => ownerReady.TrySetResult(true);
        EventHandler closedHandler = (_, _) => ownerReady.TrySetResult(false);
        owner.Opened += openedHandler;
        owner.Closed += closedHandler;

        if (owner.IsVisible)
        {
            ownerReady.TrySetResult(true);
        }

        return WaitForOwnerAsync();

        async Task<bool> WaitForOwnerAsync()
        {
            try
            {
                return await ownerReady.Task.ConfigureAwait(true);
            }
            finally
            {
                owner.Opened -= openedHandler;
                owner.Closed -= closedHandler;
            }
        }
    }

    private static string ToString(object e, StringBuilder stringBuilder)
    {
        if (e is AggregateException aggregateException)
        {
            foreach (Exception innterException in aggregateException.InnerExceptions)
            {
                stringBuilder.AppendLine();
                ToString(innterException, stringBuilder);
            }
        }

        if (e is Exception exception)
        {
            stringBuilder.Append(exception);
        }

        return e.ToString() ?? "Unbekannter Fehler";
    }
}
