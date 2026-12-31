using Microsoft.JSInterop;

namespace CelloManager.UI;

public sealed class PageReloader(IJSRuntime runtime) : IPageReloader
{
    private IJSObjectReference? _module;

    public async Task<string?> GetRememberedVersion() => await (await GetModule().ConfigureAwait(true)).InvokeAsync<string?>("getRememberedVersion").ConfigureAwait(true);

    public async Task<bool> Remember(string version) => await (await GetModule().ConfigureAwait(true)).InvokeAsync<bool>("remember", version).ConfigureAwait(true);

    public async Task Forget() => await (await GetModule().ConfigureAwait(true)).InvokeVoidAsync("forget").ConfigureAwait(true);

    public async Task Reload() => await (await GetModule().ConfigureAwait(true)).InvokeVoidAsync("reload").ConfigureAwait(true);

    // A failed import is not kept, so that the next call tries again.
    private async Task<IJSObjectReference> GetModule()
        => _module ??= await runtime.InvokeAsync<IJSObjectReference>("import", "./_content/CelloManager.UI/pageReload.js").ConfigureAwait(true);
}
