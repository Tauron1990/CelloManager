namespace CelloManager.Core.Logic.Https;

/// <summary>Whether other computers may use HTTP. Closing it also ends their open requests and connections.</summary>
public sealed class HttpAccess
{
    private CancellationTokenSource? _open = new();

    /// <summary>
    ///     Returns null if HTTP is closed; otherwise a token that is canceled when it is closed. A request that received the
    ///     token just before is canceled as well, so none is missed.
    /// </summary>
    public CancellationToken? Current => Volatile.Read(ref _open)?.Token;

    public void Change(bool isAllowed)
    {
        if(isAllowed)
        {
            Interlocked.CompareExchange(ref _open, new CancellationTokenSource(), null);
            return;
        }

        // Not disposed, because requests may still hold the token.
        _ = Interlocked.Exchange(ref _open, null)?.CancelAsync();
    }
}
