using Flare.Components;
using Microsoft.AspNetCore.Components;
using ReactiveUI;

namespace CelloManager.UI.Components.Foil;

/// <summary>A button that shows a PDF, with a menu beside it that saves the PDF as a file.</summary>
public sealed partial class PdfButton<TParam, TResult> : ComponentBase
{
    [Parameter]
    public IReactiveCommand<TParam, TResult>? ShowCommand { get; set; }

    [Parameter]
    public IReactiveCommand<TParam, TResult>? SaveCommand { get; set; }

    [Parameter]
    public TParam CommandParameter { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public string Text { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string MenuAriaLabel { get; set; } = string.Empty;

    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Outlined;

    [Parameter]
    public bool FullWidth { get; set; }
}
