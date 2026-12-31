using System.Runtime.InteropServices;

namespace CelloManager.UI.Hosting;

/// <summary>Turns the signals that end a program into a request for an orderly end. Windows is not affected.</summary>
/// <remarks>
///     The host handles signals only after it is built, but registering the services already migrates <c>tasks.db</c>.
///     A program that is ended at that moment leaves a row in <c>__EFMigrationsLock</c>, and every later start then hangs.
///     This must therefore exist before anything else.
/// </remarks>
public sealed class StopSignals : IDisposable
{
    private static readonly PosixSignal[] Signals = [PosixSignal.SIGHUP, PosixSignal.SIGINT, PosixSignal.SIGQUIT, PosixSignal.SIGTERM];

    private readonly CancellationTokenSource _source = new();
    private readonly PosixSignalRegistration[] _registrations;

    public StopSignals() => _registrations = OperatingSystem.IsWindows() ? [] : [.. Signals.Select(signal => PosixSignalRegistration.Create(signal, Handle))];

    /// <summary>Cancelled by the first signal.</summary>
    public CancellationToken Token => _source.Token;

    // The source is not disposed, because a second signal may still be on its way.
    public void Dispose()
    {
        foreach (PosixSignalRegistration registration in _registrations) registration.Dispose();
    }

    private void Handle(PosixSignalContext context)
    {
        context.Cancel = true;
        _source.Cancel();
    }
}
