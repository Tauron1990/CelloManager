using System;
using System.Threading;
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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Exceptions;
using LogEventLevel = Serilog.Events.LogEventLevel;

namespace CelloManager;

internal sealed class AppServiceHost(DataModuleConfiguration? dataModuleConfiguration = null) : IAsyncDisposable
{
    private readonly StartUpTask _startupTask = new();
    
    private IHost? _host;

    public void Build(string[] args)
    {
        if (_host is not null)
        {
            throw new InvalidOperationException("Host is already initialized");
        }

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        builder.Environment.ApplicationName = "CelloManager";
        #if DEBUG
        builder.Environment.EnvironmentName = Environments.Development;
        #else
        builder.Environment.EnvironmentName = Environments.Production;
        #endif

        ConfigurateLogger(builder.Logging);
        ConfigureServices(builder.Services);

        _host = builder.Build();
        Logger.Sink = new AvaloniaLogSink(_host.Services.GetRequiredService<ILoggerFactory>());
    }

    public void NewInstance()
    {
        try
        {
            _host?.Services.GetRequiredService<MainWindowProvider>().MainWindow.Show();
        }
        catch (InvalidOperationException)
        {
            //Properly Not Initilized
        }
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_host is null)
        {
            throw new InvalidOperationException("Host is not initialized");
        }

        _startupTask.HostStartUpTask = StartHostAsync(_host, cancellationToken);
        return _startupTask.HostStartUpTask;
    }

    public TType Activate<TType>()
    {
        return _host is null
            ? throw new InvalidOperationException("Host is not initialized")
            : ActivatorUtilities.GetServiceOrCreateInstance<TType>(_host.Services);
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is null)
        {
            return;
        }

        IHost host = _host;
        Task startupTask = _startupTask.HostStartUpTask;
        await Task.WhenAny(startupTask).ConfigureAwait(false);
        _ = startupTask.Exception;


        try
        {
            await host.StopAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
        }
        finally
        {
            try
            {
                host.Dispose();
            }
            finally
            {
                _host = null;
            }
        }
    }

    private void ConfigureServices(IServiceCollection collection)
    {
        collection.AddSingleton(Log.Logger);
        collection.AddSingleton(_startupTask);

        MainViewModule.Config(collection);
        DataModule.Config(collection, dataModuleConfiguration);
        ViewModelModule.Config(collection);
        LogicModule.Config(collection);
        CompModule.Config(collection);
        PrintModule.Config(collection);
        HelperModule.Config(collection);

        collection.AddSingleton<AppManager>();
        collection.AddSingleton<MainWindowProvider>();
    }

    private static async Task StartHostAsync(IHost host, CancellationToken cancellationToken)
    {
        await host.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void ConfigurateLogger(ILoggingBuilder builder)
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