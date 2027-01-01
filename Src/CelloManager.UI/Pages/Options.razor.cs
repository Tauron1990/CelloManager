using Microsoft.AspNetCore.Components;

namespace CelloManager.UI.Pages;

public partial class Options
{
    /// <summary>Common width of the frames, so that they keep their size when the tab changes.</summary>
    private const string FrameWidth = "43rem";

    private const string FrameStyle = $"max-width: {FrameWidth}; margin-inline: auto";

    /// <summary>A frame with a gap to the frame below it.</summary>
    private const string UpperFrameStyle = $"{FrameStyle}; margin-block-end: 1rem";

    /// <summary>At least as wide as the other frames, wider only if the table needs it.</summary>
    private const string TableFrameStyle = $"width: fit-content; min-width: min(100%, {FrameWidth}); max-width: 100%; margin-inline: auto";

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
