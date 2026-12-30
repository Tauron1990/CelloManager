// ReSharper disable All

using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;

namespace CelloManager.UI.Tests;

/// <summary>Serves folders from memory; every folder that was not added is unavailable.</summary>
internal sealed class FakeImportFileManager : IImportFileManager
{
    private ImportFolderContent _overview = new(null, null, []);

    public Dictionary<string, ImportFolderContent> Folders { get; } = new(StringComparer.Ordinal);

    /// <summary>Requests for these folders stay open until the test completes them.</summary>
    public Dictionary<string, TaskCompletionSource<Maybe<ImportFolderContent>>> Pending { get; } = new(StringComparer.Ordinal);

    public Exception? Error { get; set; }

    public void SetRoots(params string[] roots)
        => _overview = new ImportFolderContent(null, null, [.. roots.Select(root => new ImportFileEntry(root, root, ImportEntryKind.Folder, 0, null))]);

    public void AddFolder(string path, string? parent, params ImportFileEntry[] entries) => Folders[path] = new ImportFolderContent(path, parent, entries);

    public Task<Maybe<ImportFolderContent>> GetContent(string? path)
    {
        if(Error is not null)
        {
            return Task.FromException<Maybe<ImportFolderContent>>(Error);
        }

        if(path is not null && Pending.TryGetValue(path, out TaskCompletionSource<Maybe<ImportFolderContent>>? pending))
        {
            return pending.Task;
        }

        Maybe<ImportFolderContent> result = Unit.Default;
        if(path is null)
        {
            result = _overview;
        }
        else if(Folders.TryGetValue(path, out ImportFolderContent? folder))
        {
            result = folder;
        }

        return Task.FromResult(result);
    }
}
