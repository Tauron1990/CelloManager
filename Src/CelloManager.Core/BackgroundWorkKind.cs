namespace CelloManager.Core;

public enum BackgroundWorkKind
{
    /// <summary>Deleting expired data.</summary>
    ExpiredData,

    /// <summary>Installing an update until the restart.</summary>
    Update,

    /// <summary>Optimizing and compacting the databases.</summary>
    DatabaseCare,
}
