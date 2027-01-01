using System.Reactive;
using System.Reactive.Linq;

namespace CelloManager.UI;

public static class UserInterfaceExtensions
{
    /// <summary>
    ///     Delivers the values of a service to the user interface that subscribes. On the server the services are shared by all
    ///     browsers and send from any thread, while each user interface has its own dispatcher and expects one change at a time.
    ///     The browser itself has only one thread and needs no detour.
    /// </summary>
    public static IObservable<TValue> ObserveOnUserInterface<TValue>(this IObservable<TValue> source)
        => !OperatingSystem.IsBrowser() && SynchronizationContext.Current is { } context
            ? Observable.Create<TValue>(observer => source.Materialize().Subscribe(new Forwarder<TValue>(observer, context)))
            : source;

    private sealed class Forwarder<TValue>(IObserver<TValue> target, SynchronizationContext context) : ObserverBase<Notification<TValue>>
    {
        // Contains the culture of the user interface. The dispatcher would use the one of the sender.
        private readonly ExecutionContext? _executionContext = ExecutionContext.Capture();

        private int _waiting;

        protected override void OnNextCore(Notification<TValue> value)
        {
            // The state sent on subscribing is needed for the first rendering. Overtaking waiting values would mix up the order.
            if(ReferenceEquals(SynchronizationContext.Current, context) && Volatile.Read(ref _waiting) == 0)
            {
                value.Accept(target);
                return;
            }

            Interlocked.Increment(ref _waiting);
            context.Post(_ =>
                         {
                             try
                             {
                                 Deliver(value);
                             }
                             finally
                             {
                                 Interlocked.Decrement(ref _waiting);
                             }
                         }, null);
        }

        private void Deliver(Notification<TValue> value)
        {
            if(_executionContext is null)
            {
                value.Accept(target);
                return;
            }

            ExecutionContext.Run(_executionContext, _ => value.Accept(target), null);
        }

        // Materialize turns errors and the end into values.
        protected override void OnErrorCore(Exception error) => target.OnError(error);

        protected override void OnCompletedCore()
        {
        }
    }
}
