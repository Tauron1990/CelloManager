namespace CelloManager.Core.Logic.Updates;

/// <param name="FileSystem">Identifies the file system; equal for folders that share their free space.</param>
/// <param name="Available">Free bytes for the user of the server.</param>
public sealed record FolderSpace(string FileSystem, long Available)
{
    /// <summary>Asks the file system on which the folder is or, if it does not exist yet, will be created.</summary>
    public static FolderSpace Measure(string directory)
    {
        string path = Path.GetFullPath(directory);
        return OperatingSystem.IsWindows() ? MeasureRoot(path) : MeasureMount(path);
    }

    // Windows does not tell the free space of a network path this way.
    private static FolderSpace MeasureRoot(string path)
    {
        string root = Path.GetPathRoot(path) ?? string.Empty;
        long available = root.Length == 0 || root.StartsWith(@"\\", StringComparison.Ordinal) ? long.MaxValue : new DriveInfo(root).AvailableFreeSpace;
        return new FolderSpace(root.ToUpperInvariant(), available);
    }

    // Two file systems with the same format and size count as one, which only makes the check stricter.
    private static FolderSpace MeasureMount(string path)
    {
        // A missing folder has no file system yet; it will be on the one of the nearest existing folder.
        while (!Directory.Exists(path) && Path.GetDirectoryName(path) is { } parent) path = parent;

        DriveInfo drive = new(path);
        return new FolderSpace($"{drive.DriveFormat} {drive.TotalSize}", drive.AvailableFreeSpace);
    }
}
