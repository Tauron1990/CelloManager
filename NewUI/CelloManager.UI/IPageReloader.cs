namespace CelloManager.UI;

/// <summary>Reloads the page and remembers this beyond the reload, separately for each browser tab.</summary>
public interface IPageReloader
{
    /// <summary>The server version for which this tab was reloaded, or null.</summary>
    Task<string?> GetRememberedVersion();

    /// <summary>Returns false if the browser cannot remember the version; an automatic reload could then repeat endlessly.</summary>
    Task<bool> Remember(string version);

    Task Forget();

    /// <summary>Loads the page again without files of the old version.</summary>
    Task Reload();
}
