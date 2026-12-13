using CelloManager.ViewModels;
using Xunit;

namespace CelloManager.Startup.Tests;

public sealed class OrdinaryErrorDialogCoordinatorTests
{
    [Fact]
    public async Task DialogsAreShownOneAtATime()
    {
        TaskCompletionSource<bool> firstDialogStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> finishFirstDialog = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> secondDialogStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> finishSecondDialog = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int activeDialogs = 0;
        int maximumActiveDialogs = 0;
        int dialogCount = 0;
        OrdinaryErrorDialogCoordinator coordinator = new(async _ =>
        {
            int activeCount = Interlocked.Increment(ref activeDialogs);
            UpdateMaximum(ref maximumActiveDialogs, activeCount);
            int currentDialog = Interlocked.Increment(ref dialogCount);

            try
            {
                if (currentDialog == 1)
                {
                    firstDialogStarted.TrySetResult(true);
                    await finishFirstDialog.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
                }
                else
                {
                    secondDialogStarted.TrySetResult(true);
                    await finishSecondDialog.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
                }
            }
            finally
            {
                Interlocked.Decrement(ref activeDialogs);
            }
        });

        Task firstDialog = coordinator.DisplayAsync(new InvalidOperationException("First error."));
        await firstDialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Task secondDialog = coordinator.DisplayAsync(new InvalidOperationException("Second error."));

        Assert.False(secondDialogStarted.Task.IsCompleted);
        finishFirstDialog.TrySetResult(true);
        await secondDialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        finishSecondDialog.TrySetResult(true);
        await Task.WhenAll(firstDialog, secondDialog)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(2, dialogCount);
        Assert.Equal(1, maximumActiveDialogs);
    }

    [Fact]
    public async Task FatalRequestFinishesVisibleDialogAndSkipsQueuedDialogs()
    {
        TaskCompletionSource<bool> visibleDialogStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> finishVisibleDialog = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int dialogCount = 0;
        OrdinaryErrorDialogCoordinator coordinator = new(async _ =>
        {
            Interlocked.Increment(ref dialogCount);
            visibleDialogStarted.TrySetResult(true);
            await finishVisibleDialog.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        });

        Task visibleDialog = coordinator.DisplayAsync(new InvalidOperationException("Visible error."));
        await visibleDialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Task queuedDialog = coordinator.DisplayAsync(new InvalidOperationException("Queued error."));
        Task stopAndWait = coordinator.StopAndWaitAsync();

        Assert.False(stopAndWait.IsCompleted);
        finishVisibleDialog.TrySetResult(true);
        await Task.WhenAll(visibleDialog, queuedDialog, stopAndWait)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(1, dialogCount);
    }

    private static void UpdateMaximum(ref int maximum, int value)
    {
        int currentMaximum;
        do
        {
            currentMaximum = Volatile.Read(ref maximum);
            if (value <= currentMaximum)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref maximum, value, currentMaximum) != currentMaximum);
    }
}
