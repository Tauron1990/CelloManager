using System;
using System.Threading.Tasks;
using Avalonia.Logging;
using CelloManager.Core.Comp;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using CelloManager.Core.Printing;
using CelloManager.Core.Printing.Internal;
using CelloManager.ViewModels;
using CelloManager.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Exceptions;
using LogEventLevel = Serilog.Events.LogEventLevel;

namespace CelloManager;

internal sealed class AppServiceProvider : IServiceProvider, IDisposable, IAsyncDisposable
{
    private ServiceProvider? _serviceProvider;

    public void Config(IServiceCollection collection)
    {
        MainViewModule.Config(collection);
        DataModule.Config(collection);
        ViewModelModule.Config(collection);
        LogicModule.Config(collection);
        CompModule.Config(collection);
        PrintModule.Config(collection);
        HelperModule.Config(collection);

        collection.AddLogging(ConfigurateLogger);
        collection.AddSingleton<AppManager>();
        collection.AddSingleton<MainWindowProvider>();

        _serviceProvider = collection.BuildServiceProvider();
        
        Logger.Sink = new AvaloniaLogSink(_serviceProvider.GetRequiredService<ILoggerFactory>());
    }
    
    public void SetServiceProvider(IServiceProvider serviceProvider)
    {
        _serviceProvider = (ServiceProvider)serviceProvider;
    }

    public ValueTask DisposeAsync() => _serviceProvider?.DisposeAsync() ?? ValueTask.CompletedTask;
    public void Dispose() => _serviceProvider?.Dispose();


    public object? GetService(Type serviceType) => _serviceProvider?.GetService(serviceType);

    private void ConfigurateLogger(ILoggingBuilder builder)
    {
        LoggerConfiguration config = new();

        config.Enrich.WithExceptionDetails();
        config.WriteTo.Async(c => c.File(
                                 "Log/log.txt",
                                 LogEventLevel.Information,
                                 rollingInterval: RollingInterval.Day,
                                 retainedFileCountLimit: 3,
                                 outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}"));
        #if DEBUG
        config.WriteTo.Async(c => c.Console());
        #endif


        Log.Logger = config.CreateLogger();

        builder.ClearProviders();
        builder.AddSerilog(dispose: true);
    }
}