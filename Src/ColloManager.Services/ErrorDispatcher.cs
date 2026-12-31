using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;

namespace ColloManager.Services;

[Disposable]
public sealed partial class ErrorDispatcher(ILoggerFactory loggerFactory)
{
    // ObserveOn would otherwise start a dedicated thread, which the browser does not support.
    private static readonly IScheduler DeliveryScheduler = Scheduler.Default.DisableOptimizations(typeof(ISchedulerLongRunning));

    [Dispose] private readonly Subject<ErrorMessage> _errors = new();

    public IObservable<ErrorMessage> Errors
    {
        get
        {
            ThrowIfDisposed();
            return _errors.ObserveOn(DeliveryScheduler).AsObservable();
        }
    }

    public ILogger AquireLogger<TContext>() => loggerFactory.CreateLogger<TContext>();

    public void Send(Exception error)
    {
        ThrowIfDisposed();
        _errors.OnNext(new ErrorMessage(error.GetType().Name, error.Message));
    }

    public void Send(ErrorMessage error)
    {
        ThrowIfDisposed();
        _errors.OnNext(error);
    }
}