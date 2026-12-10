using System;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.Core.Data;

[Disposable]
public sealed partial class ErrorDispatcher
{
    [Dispose]
    private readonly Subject<Exception> _errors = new();

    public IObservable<Exception> Errors
    {
        get
        {
            ThrowIfDisposed(); 
            return _errors.ObserveOn(Scheduler.Default).AsObservable();
        }
    }

    public void Send(Exception error)
    {
        ThrowIfDisposed();
        _errors.OnNext(error);
    }
}