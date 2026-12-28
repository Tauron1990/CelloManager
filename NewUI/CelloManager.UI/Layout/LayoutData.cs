using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.Layout;

public sealed partial class LayoutData : ReactiveObject
{
    [Reactive]
    public partial string PageTitle { get; set; }
}