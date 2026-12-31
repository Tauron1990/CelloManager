namespace CelloManager.Core.Logic.Updates;

/// <param name="FileSystem">Identifies the file system; equal for folders that share their free space.</param>
/// <param name="Available">Free bytes for the user of the server.</param>
public sealed record FolderSpace(string FileSystem, long Available)
{
    /// <summary>Asks the file system on which the folder is or, if it does not exist yet, will be created.</summary>
    public static FolderSpace Measure(string directory) => throw new NotImplementedException();
}
