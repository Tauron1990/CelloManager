// ReSharper disable All
using System.Globalization;
using System.Reactive.Subjects;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class UserInterfaceExtensionsTests
{
    [Fact]
    public void WithoutADispatcher_ValuesPassUnchanged()
    {
        Run(null, () =>
                  {
                      Subject<int> source = new();

                      Assert.Same(source, source.ObserveOnUserInterface());
                  });
    }

    [Fact]
    public void StateSentOnSubscribing_ArrivesAtOnce()
    {
        QueueContext context = new();
        List<int> received = [];
        using BehaviorSubject<int> source = new(1);

        Run(context, () => source.ObserveOnUserInterface().Subscribe(received.Add));

        Assert.Equal([1], received);
    }

    [Fact]
    public void ValuesOfOtherThreads_WaitForTheDispatcherAndKeepTheirOrder()
    {
        QueueContext context = new();
        List<int> received = [];
        using Subject<int> source = new();
        Run(context, () => source.ObserveOnUserInterface().Subscribe(received.Add));

        Run(null, () => source.OnNext(1));
        Assert.Empty(received);

        // Sent by the dispatcher itself, but later than the waiting value.
        Run(context, () => source.OnNext(2));
        Assert.Empty(received);

        context.RunAll();
        Assert.Equal([1, 2], received);
    }

    [Fact]
    public void WaitingValues_AreDroppedAfterTheSubscriptionEnds()
    {
        QueueContext context = new();
        List<int> received = [];
        using Subject<int> source = new();
        IDisposable? subscription = null;
        Run(context, () => subscription = source.ObserveOnUserInterface().Subscribe(received.Add));

        Run(null, () => source.OnNext(1));
        subscription!.Dispose();
        context.RunAll();

        Assert.Empty(received);
    }

    [Fact]
    public void ErrorsAndTheEnd_FollowTheValues()
    {
        QueueContext context = new();
        List<string> received = [];
        using Subject<int> failing = new();
        using Subject<int> ending = new();
        Run(context, () =>
                     {
                         failing.ObserveOnUserInterface().Subscribe(value => received.Add($"{value}"), error => received.Add(error.Message));
                         ending.ObserveOnUserInterface().Subscribe(value => received.Add($"{value}"), () => received.Add("end"));
                     });

        Run(null, () =>
                  {
                      failing.OnNext(1);
                      failing.OnError(new InvalidOperationException("error"));
                      ending.OnNext(2);
                      ending.OnCompleted();
                  });
        context.RunAll();

        Assert.Equal(["1", "error", "2", "end"], received);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValuesOfOtherThreads_AreFormattedInTheLanguageOfTheSubscriber(bool isBusy)
    {
        Dispatcher dispatcher = Dispatcher.CreateDefault();
        TaskCompletionSource<string> received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using ManualResetEventSlim release = new(!isBusy);
        using Subject<double> source = new();
        await dispatcher.InvokeAsync(() => RunIn("en-US", () => source.ObserveOnUserInterface().Subscribe(value => received.SetResult($"{value:N2}"))));

        Task busy = Task.Run(() => dispatcher.InvokeAsync(() => release.Wait()), TestContext.Current.CancellationToken);
        await Task.Run(() => RunIn("de-DE", () => source.OnNext(1234.5)), TestContext.Current.CancellationToken);
        release.Set();
        await busy;

        Assert.Equal("1,234.50", await received.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    private static void RunIn(string culture, Action action)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static void Run(SynchronizationContext? context, Action action)
    {
        SynchronizationContext? previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            action();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    private sealed class QueueContext : SynchronizationContext
    {
        private readonly Queue<Action> _waiting = new();

        public override void Post(SendOrPostCallback d, object? state) => _waiting.Enqueue(() => d(state));

        public void RunAll()
        {
            while (_waiting.TryDequeue(out Action? action))
            {
                Run(this, action);
            }
        }
    }
}
