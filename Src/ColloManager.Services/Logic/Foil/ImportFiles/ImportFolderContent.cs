namespace ColloManager.Services.Logic.Foil.ImportFiles;

/// <param name="Path">Full path of the folder; null for the overview of all permitted directories.</param>
/// <param name="ParentPath">Full path of the folder above; null for a permitted directory itself and for the overview.</param>
/// <param name="Entries">Subfolders and importable files in no particular order.</param>
public sealed record ImportFolderContent(string? Path, string? ParentPath, ImportFileEntry[] Entries);
