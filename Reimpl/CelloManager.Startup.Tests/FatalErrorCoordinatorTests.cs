using CelloManager;
using CelloManager.Views.Controls;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Startup.Tests;

public sealed class FatalErrorCoordinatorTests
{
    [Theory]
    [InlineData(true, "Die Anwendung konnte nicht gestartet werden")]
    [InlineData(false, "Ein schwerwiegender Fehler ist aufgetreten")]
    public void StartUpErrorUsesContextSpecificGermanText(bool isStartupFailure, string expectedText)
    {
        Assert.Equal(expectedText, StartUpError.GetContextText(isStartupFailure));
    }

    [Fact]
    public async Task FatalShutdownWaitsForDialogAcknowledgment()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        TaskCompletionSource<bool> dialogStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> acknowledgment = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int shutdownCount = 0;
        int dispatchCount = 0;
        FatalErrorCoordinator coordinator = new(
            async action =>
            {
                Interlocked.Increment(ref dispatchCount);
                await action();
            },
            () => Task.CompletedTask,
            () => Task.FromResult(true),
            (_, _) =>
            {
                dialogStarted.TrySetResult(true);
                return acknowledgment.Task;
            },
            () => Interlocked.Increment(ref shutdownCount),
            loggerFactory.CreateLogger("FatalErrorCoordinatorTests"));

        Task request = coordinator.RequestAsync(new InvalidOperationException("Fatal runtime error."), isStartupFailure: false);

        await dialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(0, shutdownCount);

        acknowledgment.TrySetResult(true);
        await request.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(1, dispatchCount);
        Assert.Equal(1, shutdownCount);
    }

    [Fact]
    public async Task ConcurrentStartupAndRuntimeFailuresShareTheFirstPresentation()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        TaskCompletionSource<bool> dialogStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> acknowledgment = new(TaskCreationOptions.RunContinuationsAsynchronously);
        InvalidOperationException startupError = new("Startup failure.");
        InvalidOperationException runtimeError = new("Runtime failure.");
        Exception? displayedError = null;
        bool displayedAsStartup = false;
        int dialogCount = 0;
        int shutdownCount = 0;
        FatalErrorCoordinator coordinator = new(
            action => action(),
            () => Task.CompletedTask,
            () => Task.FromResult(true),
            (exception, isStartupFailure) =>
            {
                displayedError = exception;
                displayedAsStartup = isStartupFailure;
                Interlocked.Increment(ref dialogCount);
                dialogStarted.TrySetResult(true);
                return acknowledgment.Task;
            },
            () => Interlocked.Increment(ref shutdownCount),
            loggerFactory.CreateLogger("FatalErrorCoordinatorTests"));
        Task? startupRequest = null;
        Task? runtimeRequest = null;

        Task startupCaller = Task.Run(() =>
        {
            startupRequest = coordinator.RequestAsync(startupError, isStartupFailure: true);
        }, TestContext.Current.CancellationToken);
        Task runtimeCaller = Task.Run(() =>
        {
            runtimeRequest = coordinator.RequestAsync(runtimeError, isStartupFailure: false);
        }, TestContext.Current.CancellationToken);
        await Task.WhenAll(startupCaller, runtimeCaller)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await dialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Same(startupRequest, runtimeRequest);
        Assert.Equal(1, dialogCount);
        Assert.True(ReferenceEquals(displayedError, startupError) || ReferenceEquals(displayedError, runtimeError));
        Assert.Equal(ReferenceEquals(displayedError, startupError), displayedAsStartup);

        acknowledgment.TrySetResult(true);
        await startupRequest!.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(1, shutdownCount);
    }

    [Fact]
    public async Task EarlyFatalFailureWaitsForOwnerBeforeShowingDialog()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        TaskCompletionSource<bool> ownerOpened = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> dialogStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> acknowledgment = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int shutdownCount = 0;
        FatalErrorCoordinator coordinator = new(
            action => action(),
            () => Task.CompletedTask,
            () => ownerOpened.Task,
            (_, _) =>
            {
                dialogStarted.TrySetResult(true);
                return acknowledgment.Task;
            },
            () => Interlocked.Increment(ref shutdownCount),
            loggerFactory.CreateLogger("FatalErrorCoordinatorTests"));

        Task request = coordinator.RequestAsync(new InvalidOperationException("Failure before window opened."), isStartupFailure: false);

        Assert.False(dialogStarted.Task.IsCompleted);
        Assert.Equal(0, shutdownCount);
        ownerOpened.TrySetResult(true);
        await dialogStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        acknowledgment.TrySetResult(true);
        await request.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(1, shutdownCount);
    }

    [Fact]
    public async Task ClosedOwnerSkipsDialogAndFallsBackToShutdown()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        int dialogCount = 0;
        int shutdownCount = 0;
        FatalErrorCoordinator coordinator = new(
            action => action(),
            () => Task.CompletedTask,
            () => Task.FromResult(false),
            (_, _) =>
            {
                Interlocked.Increment(ref dialogCount);
                return Task.CompletedTask;
            },
            () => Interlocked.Increment(ref shutdownCount),
            loggerFactory.CreateLogger("FatalErrorCoordinatorTests"));

        await coordinator.RequestAsync(new InvalidOperationException("Fatal error."), isStartupFailure: false)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(0, dialogCount);
        Assert.Equal(1, shutdownCount);
    }

    [Fact]
    public async Task DialogCreationFailureStillShutsDown()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        int shutdownCount = 0;
        FatalErrorCoordinator coordinator = new(
            action => action(),
            () => Task.CompletedTask,
            () => Task.FromResult(true),
            (_, _) => throw new InvalidOperationException("Dialog creation failed."),
            () => Interlocked.Increment(ref shutdownCount),
            loggerFactory.CreateLogger("FatalErrorCoordinatorTests"));

        await coordinator.RequestAsync(new InvalidOperationException("Fatal error."), isStartupFailure: true)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(1, shutdownCount);
    }

    [Fact]
    public async Task DispatcherFailureFallsBackToShutdown()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        int dialogCount = 0;
        int shutdownCount = 0;
        FatalErrorCoordinator coordinator = new(
            _ => Task.FromException(new InvalidOperationException("Dispatcher is unavailable.")),
            () => Task.CompletedTask,
            () => Task.FromResult(true),
            (_, _) =>
            {
                Interlocked.Increment(ref dialogCount);
                return Task.CompletedTask;
            },
            () => Interlocked.Increment(ref shutdownCount),
            loggerFactory.CreateLogger("FatalErrorCoordinatorTests"));

        await coordinator.RequestAsync(new InvalidOperationException("Fatal error."), isStartupFailure: false)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(0, dialogCount);
        Assert.Equal(1, shutdownCount);
    }
}
