using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Flare.Components;
using Microsoft.AspNetCore.Components.Forms;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class DataTransferViewModel(
    ErrorDispatcher errorDispatcher,
    ISpoolManager spoolManager,
    IFlareDownload download,
    ImportFileBrowserViewModel serverFiles,
    InventoryImportSignal importSignal) : ViewModelBase(errorDispatcher)
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    [Reactive]
    public partial string? Text { get; set; }

    [Reactive]
    public partial string? TextError { get; private set; }

    [Reactive]
    public partial string? FileName { get; private set; }

    [Reactive]
    public partial string? FileError { get; private set; }

    [Reactive]
    public partial bool IsBusy { get; private set; }

    [Reactive]
    public partial string? Message { get; private set; }

    [Reactive]
    public partial string? Error { get; private set; }

    [Reactive]
    public partial bool IsDialogOpen { get; set; }

    [Reactive]
    public partial string? Question { get; private set; }

    /// <summary>Reads the chosen file at once, because the browser forgets it with the next selection.</summary>
    public Task SelectFile(IReadOnlyList<IBrowserFile> files) => Task.CompletedTask;

    [ReactiveCommand]
    private Task Export() => Task.CompletedTask;

    [ReactiveCommand]
    private void RequestTextImport()
    {
    }

    [ReactiveCommand]
    private void RequestFileImport()
    {
    }

    [ReactiveCommand]
    private void RequestServerImport()
    {
    }

    [ReactiveCommand]
    private Task ConfirmImport() => Task.CompletedTask;

    [ReactiveCommand]
    private void CancelImport()
    {
    }
}
