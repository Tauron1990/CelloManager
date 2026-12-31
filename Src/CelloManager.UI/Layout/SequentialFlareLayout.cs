using Flare.Components;

namespace CelloManager.UI.Layout;

/// <summary>
///     Works around a race in <see cref="FlareLayout" /> 0.75.0. Its work after each rendering waits for the browser, and
///     overlapping runs register a floating drawer twice. Removing it then fails with an index out of range as soon as the
///     window gets wider or the drawer closes. Here the runs wait for each other. Replace it with FlareLayout once Flare is fixed.
/// </summary>
public sealed class SequentialFlareLayout : FlareLayout
{
    // Not disposed: a waiting run may still release it after the component is gone, and it holds no unmanaged resources.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _isDisposed;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await _gate.WaitAsync().ConfigureAwait(true);
        try
        {
            if(!_isDisposed)
            {
                await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public override ValueTask DisposeAsync()
    {
        _isDisposed = true;
        return base.DisposeAsync();
    }
}
