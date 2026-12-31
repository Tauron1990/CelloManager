using System.Reactive.Disposables;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using Excubo.Generators.Blazor;
using Flare.Abstractions;
using Microsoft.AspNetCore.Components;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI.Layout;

[Disposable]
[GenerateSetParametersAsync]
public partial class MainLayout
{
    [Dispose] private IDisposable _subscription = Disposable.Empty;

    // Must be bound: Flare applies a constant Open value again on the next render and undoes the toggle.
    private bool _drawerOpen = true;

    [CascadingParameter]
    public LayoutData? LayoutData { get; set; }

    protected override void OnInitialized()
    {
        _subscription = ErrorDispatcher
                       .Errors
                       .ObserveOnUserInterface()
                       .Subscribe(ShowError);
        base.OnInitialized();
    }

    private void ShowError(ErrorMessage error)
    {
        SnackbarSeverity severity = error.Severity == LogSeverity.Warning ? SnackbarSeverity.Warning : SnackbarSeverity.Error;
        SnackbarService.Show(error.FormatForUI(), severity, 15000);
    }
}