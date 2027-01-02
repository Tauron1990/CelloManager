// ReSharper disable All

using EverTask.Logger;
using Microsoft.Extensions.Logging;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>
///     Writes only warnings and errors of EverTask to the console. Its own logger reports every consumer of every server, and the
///     tests, which start hundreds of servers side by side, then wait for the lock of the console most of the time.
/// </summary>
internal sealed class QuietEverTaskLogger<T> : IEverTaskLogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Warning and < LogLevel.None;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if(IsEnabled(logLevel)) Console.WriteLine($"{logLevel}: {typeof(T).Name}: {formatter(state, exception)} {exception}");
    }
}
