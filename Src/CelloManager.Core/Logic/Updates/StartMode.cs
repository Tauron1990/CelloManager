namespace CelloManager.Core.Logic.Updates;

public enum StartMode
{
    /// <summary>The server runs without a pending update.</summary>
    Normal,

    /// <summary>The server runs as the new version, watched by the previous one.</summary>
    FirstStart,

    /// <summary>The program does not serve requests; it watches the first start of the new version.</summary>
    Supervise,

    /// <summary>The program was started around the script while an update is pending and must not touch the databases.</summary>
    Refuse,
}
