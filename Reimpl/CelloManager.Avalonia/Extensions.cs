using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives.Extensions;

namespace CelloManager;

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
            ? retry.Subscribe(_ => { }, ex => errorDispatcher.TryReportFatal(ex))
            : retry.Subscribe(onNext, ex => errorDispatcher.TryReportFatal(ex));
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
                errorDispatcher.TryReportFatal(ex);
                observer.OnError(ex);
            },
            observer.OnCompleted);
    }
    
    public static IObservable<TValue> NotNull<TValue>(this IObservable<TValue?> observable) 
        where TValue : notnull
        => observable.Where(x => x is not null).Select(x => x!);
}