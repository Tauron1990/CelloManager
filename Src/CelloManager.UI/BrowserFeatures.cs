using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace CelloManager.UI;

/// <summary>Asks the browser through a script of this library.</summary>
public sealed class BrowserFeatures(IJSRuntime runtime, ILogger<BrowserFeatures> logger) : IBrowserFeatures
{
    public Task<string> GetUserAgent() => Invoke("getUserAgent", string.Empty);

    public Task<bool> CanCopy() => Invoke("canCopy", false);

    public Task<bool> Copy(string text) => Invoke("copy", false, text);

    public async Task<TabResult> OpenTab(string address)
        => await Invoke("openTab", string.Empty, address).ConfigureAwait(true) switch
        {
            "opened" => TabResult.Opened,
            "blocked" => TabResult.Blocked,
            _ => TabResult.Failed,
        };

    private async Task<TResult> Invoke<[DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties
        )]
        TResult>(string function, TResult fallback, params object?[] arguments)
    {
        try
        {
            IJSObjectReference module = await runtime.InvokeAsync<IJSObjectReference>("import", "./_content/CelloManager.UI/browserFeatures.js").ConfigureAwait(true);
            await using (module.ConfigureAwait(true))
            {
                return await module.InvokeAsync<TResult>(function, arguments).ConfigureAwait(true);
            }
        }
        catch (Exception error)
        {
            logger.LogDebug(new EventId(13009, "BrowserFeatureFailed"), error, "The browser function {Function} failed", function);
            return fallback;
        }
    }
}
