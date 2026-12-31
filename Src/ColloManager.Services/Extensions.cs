using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Text;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives.Extensions.Reactive;

namespace ColloManager.Services;

public static class Extensions
{
    public static TValue DisposeWith<TValue>(this TValue disposable, ICollection<IDisposable> compositeDisposable)
        where TValue : IDisposable
    {
        compositeDisposable.Add(disposable);
        return disposable;
    }

    public static IDisposable DurableSubscribe<TValue>(this IObservable<TValue> observable, ErrorDispatcher errorDispatcher, Action<TValue>? onNext = null)
    {
        ILogger logger = errorDispatcher.AquireLogger<IObservable<TValue>>();
        IObservable<TValue> retry = observable
            #pragma warning disable CS8714 // The type cannot be used as type parameter in the generic type or method. Nullability of type argument doesn't match 'notnull' constraint.
           .OnErrorRetry<TValue, Exception>(
                #pragma warning restore CS8714 // The type cannot be used as type parameter in the generic type or method. Nullability of type argument doesn't match 'notnull' constraint.
                ex =>
                {
                    logger.LogError(ex, "Error in Observable occured");
                    errorDispatcher.Send(ex);
                }, 5);

        return onNext is null
            ? retry.Subscribe(_ => { }, errorDispatcher.Send)
            : retry.Subscribe(onNext, errorDispatcher.Send);
    }

    public static IDisposable DurableSubscribe<TValue>(this IObservable<TValue> observable, ErrorDispatcher errorDispatcher, IObserver<TValue> observer)
    {
        ILogger logger = errorDispatcher.AquireLogger<IObservable<TValue>>();
        IObservable<TValue> retry = observable
            #pragma warning disable CS8714 // The type cannot be used as type parameter in the generic type or method. Nullability of type argument doesn't match 'notnull' constraint.
           .OnErrorRetry<TValue, Exception>(
                #pragma warning restore CS8714 // The type cannot be used as type parameter in the generic type or method. Nullability of type argument doesn't match 'notnull' constraint.
                ex =>
                {
                    logger.LogError(ex, "Error in Observable occured");
                    errorDispatcher.Send(ex);
                }, 5);

        return retry.Subscribe(
            observer.OnNext,
            ex =>
            {
                errorDispatcher.Send(ex);
                observer.OnError(ex);
            },
            observer.OnCompleted);
    }

    public static IObservable<TValue> NotNull<TValue>(this IObservable<TValue?> observable)
        where TValue : notnull
        => observable.Where(x => x is not null).Select(x => x!);

    public static string FilterChar(this in ReadOnlySpan<char> input, Func<char, bool> filter)
    {
        StringBuilder builder = new(input.Length);

        foreach (char c in input)
        {
            if(filter(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    public static IObservable<TSource> Synchronize<TSource>(this IObservable<TSource> source, Lock gate)
    {
        return Observable.Create<TSource>(o =>
                                          {
                                              return source.Subscribe(
                                                  v =>
                                                  {
                                                      using Lock.Scope _ = gate.EnterScope();
                                                      o.OnNext(v);
                                                  },
                                                  e =>
                                                  {
                                                      using Lock.Scope _ = gate.EnterScope();
                                                      o.OnError(e);
                                                  },
                                                  () =>
                                                  {
                                                      using Lock.Scope _ = gate.EnterScope();
                                                      o.OnCompleted();
                                                  });
                                          });
    }

    public static IDisposable EnterReadLockScope(this ReaderWriterLockSlim locker)
    {
        locker.EnterReadLock();

        return Disposable.Create(locker, l => l.ExitReadLock());
    }

    public static IDisposable EnterWriteLockScope(this ReaderWriterLockSlim locker)
    {
        locker.EnterWriteLock();

        return Disposable.Create(locker, l => l.ExitWriteLock());
    }
}