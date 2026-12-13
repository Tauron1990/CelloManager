using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace CelloManager;

internal sealed class FatalErrorCoordinator(
    Func<Func<Task>, Task> dispatchToUiThreadAsync,
    Func<Task> stopOrdinaryErrorDialogsAsync,
    Func<Task<bool>> waitForOwnerToOpenAsync,
    Func<Exception, bool, Task> showDialogAsync,
    Action shutdown,
    ILogger logger)
{
    private readonly Lock _sync = new();
    private Task? _requestTask;
    private int _shutdownRequested;

    public bool IsStarted
    {
        get
        {
            lock (_sync)
            {
                return _requestTask is not null;
            }
        }
    }

    public Task RequestAsync(Exception exception, bool isStartupFailure)
    {
        ArgumentNullException.ThrowIfNull(exception);

        lock (_sync)
        {
            return _requestTask ??= RunAsync(exception, isStartupFailure);
        }
    }

    public void ShutdownAfterDispatcherFailure(Exception exception)
    {
        logger.LogError(exception, "Could not dispatch the fatal-error dialog to the UI thread");
        ShutdownOnce();
    }

    private async Task RunAsync(Exception exception, bool isStartupFailure)
    {
        try
        {
            await dispatchToUiThreadAsync(() => PresentOnUiThreadAsync(exception, isStartupFailure)).ConfigureAwait(false);
        }
        catch (Exception dispatchException)
        {
            logger.LogError(dispatchException, "Could not dispatch the fatal-error dialog to the UI thread");
            ShutdownOnce();
        }
    }

    private async Task PresentOnUiThreadAsync(Exception exception, bool isStartupFailure)
    {
        logger.LogError(exception, "Fatal Error Occurred {IsStartupFailure}", isStartupFailure);

        try
        {
            await stopOrdinaryErrorDialogsAsync().ConfigureAwait(true);

            if (!await waitForOwnerToOpenAsync().ConfigureAwait(true))
            {
                logger.LogError(exception, "Fatal-error dialog owner closed before the dialog could be displayed");
                return;
            }

            await showDialogAsync(exception, isStartupFailure).ConfigureAwait(true);
        }
        catch (Exception presentationException)
        {
            logger.LogError(presentationException, "Could not display the fatal-error dialog");
        }
        finally
        {
            ShutdownOnce();
        }
    }

    private void ShutdownOnce()
    {
        if (Interlocked.Exchange(ref _shutdownRequested, 1) != 0)
        {
            return;
        }

        try
        {
            shutdown();
        }
        catch (Exception shutdownException)
        {
            logger.LogCritical(shutdownException, "Could not shut down after a fatal application error");
        }
    }
}
