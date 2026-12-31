using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Excubo.Generators.Blazor;
using Microsoft.AspNetCore.Components;

namespace CelloManager.UI.Components;

[GenerateSetParametersAsync]
public partial class ObservableRenderer<TData>
{
    private readonly SerialDisposable _serialDisposable = new();

    private ValueState<TData>? CurrentValue
    {
        get;
        set
        {
            field = value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    [Parameter]
    public IObservable<TData>? Observable { get; set; }

    [Parameter]
    public RenderFragment<TData>? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? Compled { get; set; }

    [Parameter]
    public RenderFragment<Exception>? Error { get; set; }

    public void Dispose() => _serialDisposable.Dispose();

    protected override void OnParametersSet()
    {
        if(Observable is null)
        {
            _serialDisposable.Disposable = Disposable.Empty;
        }
        else
        {
            _serialDisposable.Disposable =
                Observable
                   .DistinctUntilChanged()
                   .Subscribe(
                        value => CurrentValue = value,
                        error =>
                        {
                            ErrorDispatcher.Send(error);
                            CurrentValue = error;
                        },
                        () => CurrentValue = Unit.Default);
        }

        base.OnParametersSet();
    }
}

#pragma warning disable MA0048
public readonly union ValueState<TData>(Exception, TData, Unit);
#pragma warning restore MA0048