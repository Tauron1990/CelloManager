using ColloManager.Services.Logic.Foil.ImportFiles;

namespace CelloManager.UI.ViewModels;

/// <summary>An entry of the import explorer, prepared for display.</summary>
public sealed record ImportFileModel(string Path, string Name, ImportEntryKind Kind, string? Details)
{
    public bool IsFolder => Kind == ImportEntryKind.Folder;
}
