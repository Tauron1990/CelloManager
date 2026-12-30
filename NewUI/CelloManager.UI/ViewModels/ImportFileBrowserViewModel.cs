using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

/// <summary>Browses the import directories of the server and holds the selected file.</summary>
public sealed partial class ImportFileBrowserViewModel(ErrorDispatcher errorDispatcher, IImportFileManager importFiles) : ViewModelBase(errorDispatcher)
{
    [Reactive]
    public partial string? CurrentPath { get; private set; }

    [Reactive]
    public partial IReadOnlyList<ImportFileModel> Entries { get; private set; }

    [Reactive]
    public partial ImportFileModel? SelectedFile { get; private set; }

    [Reactive]
    public partial bool IsLoading { get; private set; }

    [Reactive]
    public partial bool IsUnavailable { get; private set; }

    [Reactive]
    public partial bool CanGoUp { get; private set; }

    [ReactiveCommand]
    private Task Refresh() => Task.CompletedTask;

    [ReactiveCommand]
    private Task GoUp() => Task.CompletedTask;

    /// <summary>Opens a folder or selects a file.</summary>
    [ReactiveCommand]
    private Task Open(ImportFileModel entry) => Task.CompletedTask;
}
