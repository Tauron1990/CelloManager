namespace CelloManager.Core.Logic.Https;

/// <summary>Whether other computers may use HTTP. Closing it also ends their open requests and connections.</summary>
public sealed class HttpAccess
{
    /// <summary>
    ///     Returns null if HTTP is closed; otherwise a token that is canceled when it is closed. A request that received the
    ///     token just before is canceled as well, so none is missed.
    /// </summary>
    public CancellationToken? Current => throw new NotImplementedException();

    public void Change(bool isAllowed) => throw new NotImplementedException();
}
