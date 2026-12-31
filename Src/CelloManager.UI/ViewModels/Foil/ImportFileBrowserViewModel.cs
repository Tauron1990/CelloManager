using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>Browses the import directories of the server and holds the selected file.</summary>
public sealed partial class ImportFileBrowserViewModel : ViewModelBase
{
    private readonly IImportFileManager _importFiles;

    private int _latestRequest;

    /// <summary>The permitted directory if there is only one. It replaces the overview, which would have a single entry.</summary>
    private string? _onlyRoot;

    private string? _parentPath;

    public ImportFileBrowserViewModel(ErrorDispatcher errorDispatcher, IImportFileManager importFiles)
        : base(errorDispatcher)
    {
        _importFiles = importFiles;
        Entries = [];
    }

    /// <summary>Full path of the shown folder; null for the overview of all permitted directories.</summary>
    [Reactive]
    public partial string? CurrentPath { get; private set; }

    [Reactive]
    public partial IReadOnlyList<ImportFileModel> Entries { get; private set; }

    [Reactive]
    public partial ImportFileModel? SelectedFile { get; private set; }

    [Reactive]
    public partial bool IsLoading { get; private set; }

    /// <summary>The current folder is missing or not permitted.</summary>
    [Reactive]
    public partial bool IsUnavailable { get; private set; }

    [Reactive]
    public partial bool CanGoUp { get; private set; }

    [ReactiveCommand]
    private Task Refresh() => Load(CurrentPath);

    [ReactiveCommand]
    private Task GoUp() => Load(_parentPath);

    /// <summary>Opens a folder or selects a file.</summary>
    [ReactiveCommand]
    private Task Open(ImportFileModel entry)
    {
        if(entry.IsFolder)
        {
            return Load(entry.Path);
        }

        SelectedFile = entry;
        return Task.CompletedTask;
    }

    // Commands are awaited by the view, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Load(string? path)
    {
        int request = ++_latestRequest;
        IsLoading = true;
        try
        {
            ImportFolderContent? content = await Find(path).ConfigureAwait(true);
            if(path is null && request == _latestRequest)
            {
                _onlyRoot = content?.Entries is [var root] ? root.Path : null;
                path = _onlyRoot;
                content = path is null ? content : await Find(path).ConfigureAwait(true);
            }

            // The user may have opened another folder in the meantime.
            if(request == _latestRequest)
            {
                Show(path, content);
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
        finally
        {
            if(request == _latestRequest)
            {
                IsLoading = false;
            }
        }
    }

    private async Task<ImportFolderContent?> Find(string? path)
        => await _importFiles.GetContent(path).ConfigureAwait(true) is ImportFolderContent content ? content : null;

    private void Show(string? path, ImportFolderContent? content)
    {
        _parentPath = content?.ParentPath;
        CurrentPath = path;
        IsUnavailable = content is null;
        CanGoUp = path is not null && !string.Equals(path, _onlyRoot, StringComparison.Ordinal);
        Entries = content is null ? [] : Sort(content.Entries);
        SelectedFile = Entries.FirstOrDefault(entry => !entry.IsFolder && string.Equals(entry.Path, SelectedFile?.Path, StringComparison.Ordinal));
    }

    private static IReadOnlyList<ImportFileModel> Sort(IEnumerable<ImportFileEntry> entries)
        =>
        [
            .. entries.OrderBy(entry => entry.Kind != ImportEntryKind.Folder)
                      .ThenBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
                      .Select(ImportFileModel.Create),
        ];
}
