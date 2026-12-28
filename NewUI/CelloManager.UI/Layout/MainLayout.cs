using System.Reactive.Disposables;
using Excubo.Generators.Blazor;
using Flare.Abstractions;
using Microsoft.AspNetCore.Components;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Layout;

[Disposable, GenerateSetParametersAsync]
public partial class MainLayout
{
    [Dispose]
    private IDisposable _subscription = Disposable.Empty;

    [CascadingParameter]
    public LayoutData? LayoutData { get; set; }
    
    protected override void OnInitialized()
    {
        _subscription = ErrorDispatcher
                       .Errors
                       .Subscribe(error => SnackbarService.Show(error.FormatForUI(), SnackbarSeverity.Error, 15000));
        base.OnInitialized();
    }
}