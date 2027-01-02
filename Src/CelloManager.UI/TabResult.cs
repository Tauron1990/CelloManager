namespace CelloManager.UI;

/// <summary>What became of a new browser tab.</summary>
public enum TabResult
{
    /// <summary>The address could not be opened, for example because the script of this library was not loaded.</summary>
    Failed,

    Opened,

    /// <summary>The browser did not allow a new tab.</summary>
    Blocked,
}
