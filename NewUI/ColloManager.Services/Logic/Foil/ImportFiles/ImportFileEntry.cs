namespace ColloManager.Services.Logic.Foil.ImportFiles;

/// <param name="Path">Full path on the server.</param>
/// <param name="Name">Name to display; the full path for a permitted directory.</param>
/// <param name="Kind">Folder or type of the file.</param>
/// <param name="Size">Size in bytes; 0 for folders.</param>
/// <param name="Modified">Time of the last change; null for folders.</param>
public sealed record ImportFileEntry(string Path, string Name, ImportEntryKind Kind, long Size, DateTimeOffset? Modified);
