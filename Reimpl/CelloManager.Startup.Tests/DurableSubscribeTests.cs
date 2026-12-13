using System.Reactive.Linq;
using System.Collections.Concurrent;
using System.Reactive;
using System.Reactive.Disposables;
using CelloManager;
using CelloManager.Core.Data;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CelloManager.Startup.Tests;

public sealed class DurableSubscribeTests
{
    [Fact]
    public Task ActionSubscriptionHandlesExhaustedRetries() => AssertExhaustion(
        (observable, errorDispatcher) => observable.DurableSubscribe(errorDispatcher));

    [Fact]
    public Task OnNextSubscriptionHandlesExhaustedRetries() => AssertExhaustion(
        (observable, errorDispatcher) => observable.DurableSubscribe(errorDispatcher, _ => { }));

    [Fact]
    public async Task ObserverSubscriptionForwardsTerminalErrorOnce()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        ErrorDispatcher errorDispatcher = new(loggerFactory);
        InvalidOperationException error = new("Persistent observable failure.");
        int attempts = 0;
        int terminalErrorCount = 0;
        TaskCompletionSource<bool> terminalErrorReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> ordinaryErrorsReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ConcurrentQueue<Exception> ordinaryErrors = new();
        IDisposable? ordinaryErrorSubscription = null;
        IDisposable? subscription = null;

        try
        {
            ordinaryErrorSubscription = errorDispatcher.Errors.Subscribe(exception =>
            {
                ordinaryErrors.Enqueue(exception);
                if (ordinaryErrors.Count == 6)
                {
                    ordinaryErrorsReceived.TrySetResult(true);
                }
            });
            IObservable<int> observable = Observable.Defer(() =>
            {
                Interlocked.Increment(ref attempts);
                return Observable.Throw<int>(error);
            });
            IObserver<int> observer = Observer.Create<int>(
                _ => { },
                exception =>
                {
                    Assert.Same(error, exception);
                    Interlocked.Increment(ref terminalErrorCount);
                    terminalErrorReceived.TrySetResult(true);
                });

            subscription = observable.DurableSubscribe(errorDispatcher, observer);

            Assert.Same(error, await errorDispatcher.FatalError.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
            await terminalErrorReceived.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            await ordinaryErrorsReceived.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            Assert.Equal(6, attempts);
            Assert.Equal(1, terminalErrorCount);
            Assert.Equal(6, ordinaryErrors.Count);
            Assert.All(ordinaryErrors, exception => Assert.Same(error, exception));
        }
        finally
        {
            subscription?.Dispose();
            ordinaryErrorSubscription?.Dispose();
            errorDispatcher.Dispose();
        }
    }

    [Fact]
    public async Task TransientFailureRetriesSuccessfullyWithoutFatalSignal()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        ErrorDispatcher errorDispatcher = new(loggerFactory);
        InvalidOperationException error = new("Transient observable failure.");
        int attempts = 0;
        ConcurrentQueue<int> values = new();
        TaskCompletionSource<int> valueReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<Exception> ordinaryErrorReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? ordinaryErrorSubscription = null;
        IDisposable? subscription = null;

        try
        {
            ordinaryErrorSubscription = errorDispatcher.Errors.Subscribe(exception => ordinaryErrorReceived.TrySetResult(exception));
            IObservable<int> observable = Observable.Defer(() =>
                Interlocked.Increment(ref attempts) == 1
                    ? Observable.Throw<int>(error)
                    : Observable.Return(42));
            subscription = observable.DurableSubscribe(errorDispatcher, value =>
            {
                values.Enqueue(value);
                valueReceived.TrySetResult(value);
            });

            Assert.Equal(42, await valueReceived.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
            Assert.Same(error, await ordinaryErrorReceived.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

            Assert.Equal(2, attempts);
            Assert.Equal([42], values);
            Assert.False(errorDispatcher.FatalError.IsCompleted);
        }
        finally
        {
            subscription?.Dispose();
            ordinaryErrorSubscription?.Dispose();
            errorDispatcher.Dispose();
        }
    }

    [Fact]
    public void DisposingDurableSubscriptionDisposesSource()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        ErrorDispatcher errorDispatcher = new(loggerFactory);
        bool sourceDisposed = false;

        try
        {
            IDisposable subscription = Observable.Create<int>(observer =>
            {
                observer.OnNext(7);
                return Disposable.Create(() => sourceDisposed = true);
            }).DurableSubscribe(errorDispatcher, _ => { });

            subscription.Dispose();

            Assert.True(sourceDisposed);
            Assert.False(errorDispatcher.FatalError.IsCompleted);
        }
        finally
        {
            errorDispatcher.Dispose();
        }
    }

    [Fact]
    public async Task ConcurrentFatalReportsRetainOnlyTheFirstErrorForLateObservers()
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        ErrorDispatcher errorDispatcher = new(loggerFactory);
        InvalidOperationException[] errors = Enumerable.Range(0, 16)
            .Select(index => new InvalidOperationException($"Fatal failure {index}."))
            .ToArray();

        try
        {
            bool[] accepted = await Task.WhenAll(errors.Select(error =>
                Task.Run(() => errorDispatcher.TryReportFatal(error))));
            Exception retainedError = await errorDispatcher.FatalError.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            Assert.Single(accepted, wasAccepted => wasAccepted);
            Assert.Contains(errors, error => ReferenceEquals(error, retainedError));
            Assert.Same(retainedError, await errorDispatcher.FatalError.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
            Assert.False(errorDispatcher.TryReportFatal(new InvalidOperationException("Later failure.")));
        }
        finally
        {
            errorDispatcher.Dispose();
        }
    }

    private static async Task AssertExhaustion(
        Func<IObservable<int>, ErrorDispatcher, IDisposable> subscribe)
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(_ => { });
        ErrorDispatcher errorDispatcher = new(loggerFactory);
        InvalidOperationException error = new("Persistent observable failure.");
        int attempts = 0;
        ConcurrentQueue<Exception> ordinaryErrors = new();
        TaskCompletionSource<bool> ordinaryErrorsReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? ordinaryErrorSubscription = null;
        IDisposable? subscription = null;

        try
        {
            ordinaryErrorSubscription = errorDispatcher.Errors.Subscribe(exception =>
            {
                ordinaryErrors.Enqueue(exception);
                if (ordinaryErrors.Count == 6)
                {
                    ordinaryErrorsReceived.TrySetResult(true);
                }
            });
            IObservable<int> observable = Observable.Defer(() =>
            {
                Interlocked.Increment(ref attempts);
                return Observable.Throw<int>(error);
            });
            subscription = subscribe(observable, errorDispatcher);

            Assert.Same(error, await errorDispatcher.FatalError.WaitAsync(TimeSpan.FromSeconds(10)));
            await ordinaryErrorsReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Equal(6, attempts);
            Assert.Equal(6, ordinaryErrors.Count);
            Assert.All(ordinaryErrors, exception => Assert.Same(error, exception));
        }
        finally
        {
            subscription?.Dispose();
            ordinaryErrorSubscription?.Dispose();
            errorDispatcher.Dispose();
        }
    }
}
