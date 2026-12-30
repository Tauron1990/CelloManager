using Microsoft.AspNetCore.Components;

namespace CelloManager.UI.Pages;

public partial class Options
{
    /// <summary>Key of the tab to open; the first tab is shown without it.</summary>
    [Parameter]
    public string? Tab { get; set; }

    protected override void OnParametersSet()
    {
        ViewModel?.ShowTab(Tab);
        base.OnParametersSet();
    }

    private void OnTabSelected(string? tab) => ViewModel?.SelectTab(tab);
}
