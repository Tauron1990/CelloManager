using System;
using System.Threading;
using System.Threading.Tasks;

namespace CelloManager.ViewModels;

internal sealed class OrdinaryErrorDialogCoordinator(Func<Exception, Task> displayAsync)
{
    private readonly SemaphoreSlim _dialogGate = new(1, 1);
    private int _fatalErrorRequested;

    public async Task DisplayAsync(Exception exception)
    {
        await _dialogGate.WaitAsync().ConfigureAwait(true);
        try
        {
            if (Volatile.Read(ref _fatalErrorRequested) != 0)
            {
                return;
            }

            await displayAsync(exception).ConfigureAwait(true);
        }
        finally
        {
            _dialogGate.Release();
        }
    }

    public void Stop() => Interlocked.Exchange(ref _fatalErrorRequested, 1);

    public async Task StopAndWaitAsync()
    {
        Stop();
        await _dialogGate.WaitAsync().ConfigureAwait(true);
        _dialogGate.Release();
    }
}
