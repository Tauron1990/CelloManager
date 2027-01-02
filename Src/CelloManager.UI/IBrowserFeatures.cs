namespace CelloManager.UI;

/// <summary>What depends on the browser of the user. Nothing here fails: a missing feature is reported by the result.</summary>
public interface IBrowserFeatures
{
    /// <summary>Returns how the browser describes itself and its system, or an empty text.</summary>
    Task<string> GetUserAgent();

    /// <summary>Returns whether the page may write to the clipboard. Over plain HTTP this is only possible on localhost.</summary>
    Task<bool> CanCopy();

    /// <summary>Returns false if the browser refused it.</summary>
    Task<bool> Copy(string text);

    /// <summary>Opens an address in a new tab. Browsers only allow it within a few seconds after a click.</summary>
    /// <param name="address">Relative to the base address of the application, without a leading slash.</param>
    Task<TabResult> OpenTab(string address);
}
