using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace CelloManager.UI.Hosting.Components;

public sealed partial class App
{
    // Without prerendering: it would create every view model twice, and the first version could not use the browser yet.
    private static readonly IComponentRenderMode Mode = new InteractiveAutoRenderMode(prerender: false);

    [CascadingParameter]
    public required HttpContext Context { get; set; }

    private string BaseHref => $"{Context.Request.PathBase.Value?.TrimEnd('/')}/";
}
