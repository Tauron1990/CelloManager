using System.Reactive.Disposables;
using Flare.Abstractions;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Layout;

[Disposable]
public partial class MainLayout
{
    [Dispose]
    private IDisposable _subscription = Disposable.Empty;
    
    
    
    protected override void OnInitialized()
    {
        _subscription = ErrorDispatcher
                       .Errors
                       .Subscribe(error => SnackbarService.Show(error.FormatForUI(), SnackbarSeverity.Error, 15000));
        base.OnInitialized();
    }
}