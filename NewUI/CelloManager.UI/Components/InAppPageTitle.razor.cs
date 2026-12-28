using CelloManager.UI.Layout;
using Excubo.Generators.Blazor;
using Microsoft.AspNetCore.Components;

namespace CelloManager.UI.Components;

[GenerateSetParametersAsync]
public partial class InAppPageTitle
{
    [Parameter]
    public string Title { get; set; } = "";

    [CascadingParameter]
    public LayoutData? LayoutData { get; set; }

    protected override void OnParametersSet()
    {
        if(LayoutData is null) return;
        
        if(string.Equals(Title, LayoutData.PageTitle, StringComparison.Ordinal)) return;
        
        LayoutData.PageTitle = Title;
    }
}