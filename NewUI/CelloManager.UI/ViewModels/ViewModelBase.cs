using System.Reactive.Disposables;
using ColloManager.Services;
using ReactiveUI.Reactive;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.ViewModels;

[Disposable]
public partial class ViewModelBase : ReactiveObject, IDisposable
{
    protected ErrorDispatcher ErrorDispatcher { get; }

    [Dispose]
    protected readonly CompositeDisposable CompositeDisposable = new();

    public ViewModelBase(ErrorDispatcher errorDispatcher)
    {
        ErrorDispatcher = errorDispatcher;
        ThrownExceptions.Subscribe(errorDispatcher.Send).DisposeWith(CompositeDisposable);
    }
}