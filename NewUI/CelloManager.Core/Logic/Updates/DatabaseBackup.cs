namespace CelloManager.Core.Logic.Updates;

/// <summary>Saves and restores the databases around an update. Only used while no server has them open.</summary>
public sealed class DatabaseBackup(string databaseDirectory)
{
    public const string FolderName = "Sicherungen";
    public const int KeptBackups = 3;

    /// <summary>The folder of the backup that belongs to the update; it only exists when the backup is complete.</summary>
    public string GetDirectory(PendingUpdate update) => throw new NotImplementedException();

    /// <summary>Saves both databases, unless this update already has a complete backup, and removes the oldest backups.</summary>
    public void Create(PendingUpdate update) => throw new NotImplementedException();

    /// <summary>Restores the state of the backup; does nothing if the update has none. Can be repeated after an interruption.</summary>
    public void Restore(PendingUpdate update) => throw new NotImplementedException();
}
