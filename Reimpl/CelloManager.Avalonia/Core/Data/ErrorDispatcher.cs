using System;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.Core.Data;

[Disposable]
public sealed partial class ErrorDispatcher(ILoggerFactory loggerFactory)
{
    [Dispose]
    private readonly Subject<Exception> _errors = new();
    private readonly TaskCompletionSource<Exception> _fatalError = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public IObservable<Exception> Errors
    {
        get
        {
            ThrowIfDisposed(); 
            return _errors.ObserveOn(Scheduler.Default).AsObservable();
        }
    }

    public Task<Exception> FatalError => _fatalError.Task;

    public ILogger AquireLogger<TContext>() => loggerFactory.CreateLogger<TContext>();

    public void Send(Exception error)
    {
        ThrowIfDisposed();
        _errors.OnNext(error);
    }

    public bool TryReportFatal(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return _fatalError.TrySetResult(error);
    }
}