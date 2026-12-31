using System.Globalization;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Flare.Components;
using Microsoft.AspNetCore.Components.Forms;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>Exports the inventory and imports it from a text, a local file or a file on the server.</summary>
public sealed partial class DataTransferViewModel : ViewModelBase
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    private readonly IFlareDownload _download;
    private readonly InventoryImportSignal _importSignal;
    private readonly ImportFileBrowserViewModel _serverFiles;
    private readonly ISpoolManager _spoolManager;

    private PendingImport? _pending;

    public DataTransferViewModel(
        ErrorDispatcher errorDispatcher,
        ISpoolManager spoolManager,
        IFlareDownload download,
        ImportFileBrowserViewModel serverFiles,
        InventoryImportSignal importSignal)
        : base(errorDispatcher)
    {
        _spoolManager = spoolManager;
        _download = download;
        _serverFiles = serverFiles;
        _importSignal = importSignal;

        _textErrorHelper = this.WhenAnyValue(m => m.Text)
                               .Select(GetTextError)
                               .ToProperty(this, t => t.TextError)
                               .DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial string? Text { get; set; }

    [ObservableAsProperty]
    public partial string? TextError { get; }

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

    [Reactive]
    private partial string? FileContent { get; set; }

    /// <summary>Reads the chosen file at once, because the browser forgets it with the next selection.</summary>
    public async Task SelectFile(IReadOnlyList<IBrowserFile> files)
    {
        FileContent = null;
        FileName = null;
        FileError = files is [var file] ? GetFileError(file) : "Bitte genau eine Datei auswählen.";
        if(FileError is not null)
        {
            return;
        }

        try
        {
            string content = await ReadFile(files[0]).ConfigureAwait(true);
            if(!IsJson(content))
            {
                FileError = "Die Datei enthält keine Exportdaten.";
                return;
            }

            FileName = files[0].Name;
            FileContent = content;
        }
        catch (Exception error)
        {
            FileError = "Die Datei konnte nicht gelesen werden.";
            ErrorDispatcher.Send(error);
        }
    }

    [ReactiveCommand(CanExecute = nameof(IsIdle))]
    private Task Export()
        => Run(async () =>
               {
                   ExportResult result = await _spoolManager.ExportToJson().ConfigureAwait(true);
                   if(result is not string json)
                   {
                       Error = result is ErrorMessage error ? error.Message : "Der Export ist fehlgeschlagen.";
                       return;
                   }

                   string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                   await _download.DownloadAsync($"CelloManager-{date}.json", json, "application/json").ConfigureAwait(true);
               });

    [ReactiveCommand(CanExecute = nameof(CanImportText))]
    private void RequestTextImport() => Request(Text is null ? null : new PendingImport("dem eingefügten Text", Text));

    [ReactiveCommand(CanExecute = nameof(CanImportFile))]
    private void RequestFileImport() => Request(FileContent is null ? null : new PendingImport($"der Datei „{FileName}“", FileContent));

    [ReactiveCommand(CanExecute = nameof(CanImportServerFile))]
    private void RequestServerImport()
        => Request(
            _serverFiles.SelectedFile is { } file
                ? new PendingImport($"der Serverdatei „{file.Name}“", file.Path, file.Kind == ImportEntryKind.LegacyDatabase)
                : null);

    [ReactiveCommand]
    private async Task ConfirmImport()
    {
        PendingImport? import = IsDialogOpen ? _pending : null;
        CancelImport();
        if(import is null)
        {
            return;
        }

        await Run(async () =>
                  {
                      ErrorMessage? error = await (import.IsLegacy ? _spoolManager.ImportFromLegacy(import.Data) : _spoolManager.ImportFromJson(import.Data)).ConfigureAwait(true);
                      Error = error?.Message;
                      Message = error is null ? $"Der Import aus {import.Source} ist abgeschlossen." : null;

                      // Even a failed import may have stored some of the records.
                      _importSignal.Send();
                  }).ConfigureAwait(true);
    }

    [ReactiveCommand]
    private void CancelImport()
    {
        IsDialogOpen = false;
        _pending = null;
    }

    private void Request(PendingImport? import)
    {
        if(import is null)
        {
            return;
        }

        _pending = import;
        Message = null;
        Error = null;
        Question = $"Die Daten aus {import.Source} werden importiert. Vorhandene Mengen und Preise werden dabei überschrieben. Das kann nicht rückgängig gemacht werden.";
        IsDialogOpen = true;
    }

    // Commands are awaited by the view, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Run(Func<Task> action)
    {
        IsBusy = true;
        Message = null;
        Error = null;
        try
        {
            await action().ConfigureAwait(true);
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IObservable<bool> IsIdle() => this.WhenAnyValue(m => m.IsBusy).Select(isBusy => !isBusy);

    private IObservable<bool> CanImportText() => IsIdle().CombineLatest(this.WhenAnyValue(m => m.Text), (isIdle, text) => isIdle && IsJson(text));

    private IObservable<bool> CanImportFile() => IsIdle().CombineLatest(this.WhenAnyValue(m => m.FileContent), (isIdle, content) => isIdle && content is not null);

    private IObservable<bool> CanImportServerFile() => IsIdle().CombineLatest(_serverFiles.WhenAnyValue(m => m.SelectedFile), (isIdle, file) => isIdle && file is not null);

    // The server treats everything else as the path of a file.
    private static bool IsJson(string? text) => text.AsSpan().TrimStart() is ['[' or '{', ..];

    private static string? GetTextError(string? text)
        => string.IsNullOrWhiteSpace(text) || IsJson(text) ? null : "Bitte den Inhalt einer Exportdatei einfügen. Er beginnt mit { oder [.";

    private static string? GetFileError(IBrowserFile file)
    {
        // Dropped files are not filtered by the browser.
        if(!string.Equals(Path.GetExtension(file.Name), ".json", StringComparison.OrdinalIgnoreCase))
        {
            return "Es können nur JSON-Dateien importiert werden.";
        }

        return file.Size > MaxFileSize ? "Die Datei ist größer als 10 MB." : null;
    }

    private static async Task<string> ReadFile(IBrowserFile file)
    {
        // The default limit of OpenReadStream is only 500 KB.
        Stream stream = file.OpenReadStream(MaxFileSize);
        await using (stream.ConfigureAwait(true))
        {
            using StreamReader reader = new(stream);
            return await reader.ReadToEndAsync().ConfigureAwait(true);
        }
    }
}
