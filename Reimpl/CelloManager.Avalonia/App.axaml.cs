using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CelloManager.Core.Data;
using CelloManager.Data;
using CelloManager.ViewModels;
using CelloManager.Views;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager;

public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(Bootstrapper.ServiceProvider, this);

    public override void OnFrameworkInitializationCompleted()
    {
        Bootstrapper.DataOperationManager = Bootstrapper.ServiceProvider.GetRequiredService<DataOperationManager>();
        Bootstrapper.ServiceProvider.GetRequiredService<SpoolRepository>().Init().Wait();
        Bootstrapper.ServiceProvider.GetRequiredService<OptionsRepository>().Init().Wait();
        
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
                                 {
                                     ViewModel = Bootstrapper.ServiceProvider.GetRequiredService<MainWindowViewModel>(),
                                 };

            Window window = desktop.MainWindow;
            window.Closed += (_, _) => desktop.Shutdown();
            
            Bootstrapper.ServiceProvider.GetRequiredService<MainWindowProvider>().SetMainWindow(window);
        }

        base.OnFrameworkInitializationCompleted();
    }
}