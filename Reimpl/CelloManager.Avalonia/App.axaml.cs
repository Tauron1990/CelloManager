using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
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
    ILogger<App> logger) : Application
{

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
                mainWindow.Closed += (_, _) => desktop.Shutdown();
                provider.SetMainWindow(mainWindow);
                
                startUpTask.StartupFailureHandler = exception => ShowStartupFailureAsync(mainWindow, desktop, exception);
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

    private async Task ShowStartupFailureAsync(MainWindow owner, IClassicDesktopStyleApplicationLifetime desktop, Exception exception)
    {
        logger.LogError(exception, "Application startup failed");

        IDialogWindow<DialogResult> errorDialog = DialogHelper.CreateCustomDialog(
            new CustomDialogBuilderParams()
            {
                ContentHeader = "Start Fehlgeschladen",
                Content = new StartUpError(exception),
                Borderless = true,
                DialogHeaderIcon = DialogIconKind.Error,
                DialogButtons = [new DialogButton { Content = "Beenden"}],
            });
        

        await errorDialog.ShowDialog(owner).ConfigureAwait(true);
        desktop.Shutdown();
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