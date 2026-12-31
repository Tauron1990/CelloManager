using System.Text;
using CelloManager.Core.Logic.Logging;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;

namespace CelloManager.UI.Hosting;

/// <summary>Passes warnings and errors of the server to the message list of the clients, in addition to the log file.</summary>
public sealed class LogCollectorProvider(ServerLogManager manager) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new Collector(manager, categoryName);

    public void Dispose()
    {
        // Nothing to release: the manager belongs to the service provider.
    }

    private sealed class Collector(ServerLogManager manager, string category) : ILogger
    {
        private const int MaxLength = 2000;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is LogLevel.Warning or LogLevel.Error or LogLevel.Critical;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if(!IsEnabled(logLevel)) return;

            LogSeverity severity = logLevel == LogLevel.Warning ? LogSeverity.Warning : LogSeverity.Error;
            try
            {
                string message = Describe(formatter(state, exception), exception);
                manager.Add(new LogEntry(EntityId.CreateNew(), DateTimeOffset.UtcNow, severity, category, message));
            }
            catch (Exception)
            {
                // A message that cannot be shown must not fail the operation that logs it, and logging it would end here again.
            }
        }

        // The stack trace stays in the log file, because every client can read these entries.
        private static string Describe(string text, Exception? exception)
        {
            StringBuilder builder = new(text);
            for (Exception? current = exception; current is not null && builder.Length < MaxLength; current = current.InnerException)
            {
                builder.Append('\n').Append(current.GetType().Name).Append(": ").Append(current.Message);
            }

            return builder.Length > MaxLength ? builder.ToString(0, MaxLength) : builder.ToString();
        }
    }
}
