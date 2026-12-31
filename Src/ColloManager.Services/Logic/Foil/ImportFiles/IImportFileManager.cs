namespace ColloManager.Services.Logic.Foil.ImportFiles;

/// <summary>Browses the directories of the server from which files may be imported.</summary>
public interface IImportFileManager
{
    /// <summary>
    ///     Lists a folder, or the permitted directories if the path is null. Returns no value if the folder is missing
    ///     or not permitted; both cases are deliberately indistinguishable.
    /// </summary>
    Task<Maybe<ImportFolderContent>> GetContent(string? path);
}
