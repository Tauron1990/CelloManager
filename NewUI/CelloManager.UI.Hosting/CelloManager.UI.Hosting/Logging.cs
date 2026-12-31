using Serilog;
using Serilog.Events;
using Serilog.Exceptions;

namespace CelloManager.UI.Hosting;

public static class Logging
{
    public static void ConfigurateLogger(ILoggingBuilder builder, string logDirectory)
    {
        LoggerConfiguration config = new();

        config.Enrich.WithExceptionDetails();
        config.WriteTo.Async(c => c.File(
                                 Path.Combine(logDirectory, "log.txt"),
                                 LogEventLevel.Information,
                                 rollingInterval: RollingInterval.Day,
                                 retainedFileCountLimit: 3,
                                 outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}"));

        config.WriteTo.Async(c => c.Console());

        Log.Logger = config.CreateLogger();

        builder.ClearProviders();
        builder.AddSerilog(dispose: true);
        builder.Services.AddSingleton<ILoggerProvider, LogCollectorProvider>();
    }
}