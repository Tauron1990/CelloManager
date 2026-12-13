using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CelloManager.Data;
using CelloManager.ViewModels;
using CelloManager.Views;

namespace CelloManager;


public sealed class App(DataOperationManager dataOperationManager, MainWindowViewModel mainWindowViewModel, MainWindowProvider provider) : Application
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
                desktop.MainWindow = new MainWindow
                                     {
                                         ViewModel = mainWindowViewModel,
                                     };

                Window window = desktop.MainWindow;
                window.Closed += (_, _) => desktop.Shutdown();

                provider.SetMainWindow(window);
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