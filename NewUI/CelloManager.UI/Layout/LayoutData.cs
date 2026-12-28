using System.Reactive.Linq;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.Layout;

public sealed partial class LayoutData : ReactiveObject
{
    public LayoutData()
    {
        
    }
    
    public IObservable<string> PageTitleChanged => this.WhenAnyValue(x => x.PageTitle).StartWith(PageTitle);
    
    [Reactive]
    public partial string PageTitle { get; set; } = string.Empty;
}