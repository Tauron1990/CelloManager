// ReSharper disable All

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using System.Text;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Flare.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

public sealed class DataTransferTests : EditorTestContext
{
    private const string Area = "Import / Export";
    private const string Dialog = "[role=dialog], [role=alertdialog]";
    private const string Json = """{"Spools":[],"Prices":[]}""";
    private const string Root = @"C:\Import";
    private readonly FakeDownload _download = new();

    public DataTransferTests()
    {
        Services.AddSingleton<IFlareDownload>(_download);
        ImportFiles.SetRoots(Root);
        ImportFiles.AddFolder(
            Root,
            null,
            File("b.json", ImportEntryKind.Json, 1536),
            File("a.db", ImportEntryKind.LegacyDatabase, 10),
            File("z", ImportEntryKind.Folder, 0));
        ImportFiles.AddFolder($@"{Root}\z", Root, new ImportFileEntry($@"{Root}\z\c.json", "c.json", ImportEntryKind.Json, 1, DateTimeOffset.Now));
    }

    private DataTransferViewModel Transfer => Services.GetRequiredService<DataTransferViewModel>();

    private ImportFileBrowserViewModel Browser => Services.GetRequiredService<ImportFileBrowserViewModel>();

    [Fact]
    public async Task ExportDownloadsADatedJsonFile()
    {
        Spools.ExportResult = Json;

        await Transfer.ExportCommand.Execute();

        (string name, string content, string? type) = Assert.Single(_download.Files);
        Assert.Matches(@"^CelloManager-\d{4}-\d{2}-\d{2}\.json$", name);
        Assert.Equal((Json, "application/json"), (content, type));
        Assert.False(Transfer.IsBusy);
    }

    [Fact]
    public async Task FailedExportIsShownWithoutADownload()
    {
        Spools.ExportResult = new ErrorMessage("Export", "Nicht lesbar");

        await Transfer.ExportCommand.Execute();

        Assert.Contains("Nicht lesbar", Transfer.Error, StringComparison.Ordinal);
        Assert.Empty(_download.Files);
    }

    [Fact]
    public async Task UnreachableServerIsReportedDuringTheExport()
    {
        Spools.RequestError = new HttpRequestException("Server nicht erreichbar");

        Assert.Equal("Server nicht erreichbar", (await ReportedError(async () => await Transfer.ExportCommand.Execute())).Message);
        await AssertCanExecute(Transfer.ExportCommand.CanExecute, true);
    }

    [Theory]
    [InlineData(null, false, false)]
    [InlineData("  ", false, false)]
    [InlineData("import.json", false, true)]
    [InlineData(@"C:\Import\b.json", false, true)]
    [InlineData(" \r\n[1]", true, false)]
    [InlineData(Json, true, false)]
    public async Task OnlyJsonTextCanBeSubmitted(string? text, bool canImport, bool hasError)
    {
        DataTransferViewModel transfer = Transfer;

        transfer.Text = text;

        await AssertCanExecute(transfer.RequestTextImportCommand.CanExecute, canImport);
        Assert.Equal(hasError, transfer.TextError is not null);
    }

    [Fact]
    public async Task ImportStartsOnlyAfterTheConfirmation()
    {
        DataTransferViewModel transfer = Transfer;
        transfer.Text = Json;

        await transfer.RequestTextImportCommand.Execute();
        Assert.True(transfer.IsDialogOpen);
        Assert.Contains("überschrieben", transfer.Question, StringComparison.Ordinal);
        await transfer.CancelImportCommand.Execute();
        Assert.False(transfer.IsDialogOpen);
        await transfer.ConfirmImportCommand.Execute();
        Assert.Empty(Spools.JsonImports);

        await transfer.RequestTextImportCommand.Execute();
        await transfer.ConfirmImportCommand.Execute();

        Assert.Equal([Json], Spools.JsonImports);
        Assert.False(transfer.IsDialogOpen);
        Assert.NotNull(transfer.Message);
        Assert.Null(transfer.Error);
    }

    [Fact]
    public async Task EveryActionIsDisabledWhileAnImportRuns()
    {
        TaskCompletionSource<ErrorMessage?> running = new();
        Spools.ImportResult = running.Task;
        DataTransferViewModel transfer = Transfer;
        transfer.Text = Json;
        await transfer.SelectFile([new FakeFile("a.json", "[]")]);
        await transfer.RequestTextImportCommand.Execute();

        Task import = Start(transfer);
        await WaitUntil(() => transfer.IsBusy);
        await AssertCanExecute(transfer.ExportCommand.CanExecute, false);
        await AssertCanExecute(transfer.RequestTextImportCommand.CanExecute, false);
        await AssertCanExecute(transfer.RequestFileImportCommand.CanExecute, false);

        running.SetResult(null);
        await import;
        await AssertCanExecute(transfer.RequestTextImportCommand.CanExecute, true);
        await AssertCanExecute(transfer.RequestFileImportCommand.CanExecute, true);
    }

    [Fact]
    public async Task RejectedImportShowsTheReason()
    {
        Spools.ImportResult = Task.FromResult<ErrorMessage?>(new ErrorMessage("Import", "Datensatz 2: Name fehlt"));
        DataTransferViewModel transfer = Transfer;
        transfer.Text = Json;

        await transfer.RequestTextImportCommand.Execute();
        await transfer.ConfirmImportCommand.Execute();

        Assert.Contains("Datensatz 2: Name fehlt", transfer.Error, StringComparison.Ordinal);
        Assert.Null(transfer.Message);
    }

    [Fact]
    public async Task LostConnectionIsReportedAndTheImportCanBeRepeated()
    {
        Spools.ImportResult = Task.FromException<ErrorMessage?>(new HttpRequestException("Server nicht erreichbar"));
        DataTransferViewModel transfer = Transfer;
        transfer.Text = Json;
        await transfer.RequestTextImportCommand.Execute();

        ErrorMessage error = await ReportedError(async () => await transfer.ConfirmImportCommand.Execute());

        Assert.Equal("Server nicht erreichbar", error.Message);
        Assert.Null(transfer.Message);
        Assert.Equal(Json, transfer.Text);
        await AssertCanExecute(transfer.RequestTextImportCommand.CanExecute, true);
    }

    [Fact]
    public async Task LargeFileIsReadWithoutItsByteOrderMark()
    {
        string content = $"[{new string(' ', 600 * 1024)}\"ä\"]";
        DataTransferViewModel transfer = Transfer;
        await AssertCanExecute(transfer.RequestFileImportCommand.CanExecute, false);

        await transfer.SelectFile([new FakeFile("Export.JSON", [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(content)])]);
        Assert.Equal("Export.JSON", transfer.FileName);
        await transfer.RequestFileImportCommand.Execute();
        Assert.Contains("Export.JSON", transfer.Question, StringComparison.Ordinal);
        await transfer.ConfirmImportCommand.Execute();

        Assert.Equal(content, Assert.Single(Spools.JsonImports));
    }

    [Fact]
    public async Task UnusableFilesAreRefusedAndReplaceTheSelection()
    {
        DataTransferViewModel transfer = Transfer;
        IReadOnlyList<IBrowserFile>[] selections =
        [
            [new FakeFile("a.txt", "[]")],
            [new FakeFile("a.json", "C:\\Import\\b.json")],
            [new FakeFile("a.json", "")],
            [new FakeFile("a.json", "[]"), new FakeFile("b.json", "[]")],
            [new FakeFile("a.json", new byte[DataTransferViewModel.MaxFileSize + 1])],
        ];

        foreach (IReadOnlyList<IBrowserFile> selection in selections)
        {
            await transfer.SelectFile([new FakeFile("good.json", "[]")]);
            Assert.Null(transfer.FileError);
            await transfer.SelectFile(selection);

            Assert.NotNull(transfer.FileError);
            await AssertCanExecute(transfer.RequestFileImportCommand.CanExecute, false);
        }
    }

    [Fact]
    public async Task OnlyDirectoryOpensAtOnceWithFoldersFirst()
    {
        ImportFileBrowserViewModel browser = Browser;

        await browser.RefreshCommand.Execute();

        Assert.Equal(Root, browser.CurrentPath);
        Assert.False(browser.CanGoUp);
        Assert.Equal(["z", "a.db", "b.json"], browser.Entries.Select(entry => entry.Name));
        Assert.Contains("1,5 KB", browser.Entries[2].Details, StringComparison.Ordinal);
        Assert.False(browser.IsLoading);
    }

    [Fact]
    public async Task FoldersCanBeOpenedAndLeft()
    {
        ImportFileBrowserViewModel browser = Browser;
        await browser.RefreshCommand.Execute();
        await browser.OpenCommand.Execute(browser.Entries[2]);
        Assert.Equal("b.json", browser.SelectedFile?.Name);

        await browser.OpenCommand.Execute(browser.Entries[0]);
        Assert.Equal(($@"{Root}\z", true), (browser.CurrentPath, browser.CanGoUp));
        Assert.Null(browser.SelectedFile);

        await browser.GoUpCommand.Execute();
        Assert.Equal((Root, false), (browser.CurrentPath, browser.CanGoUp));
    }

    [Fact]
    public async Task SeveralDirectoriesStartWithTheOverview()
    {
        ImportFiles.SetRoots(Root, @"D:\Missing");
        ImportFileBrowserViewModel browser = Browser;

        await browser.RefreshCommand.Execute();
        Assert.Equal((null, false), (browser.CurrentPath, browser.CanGoUp));
        Assert.Equal([Root, @"D:\Missing"], browser.Entries.Select(entry => entry.Name));

        await browser.OpenCommand.Execute(browser.Entries[1]);
        Assert.Equal((@"D:\Missing", true, true), (browser.CurrentPath, browser.IsUnavailable, browser.CanGoUp));
        Assert.Empty(browser.Entries);

        await browser.GoUpCommand.Execute();
        Assert.Equal((null, false, 2), (browser.CurrentPath, browser.IsUnavailable, browser.Entries.Count));
    }

    [Fact]
    public async Task RefreshShowsNewFilesAndKeepsTheSelectionOnlyIfItStillExists()
    {
        ImportFileBrowserViewModel browser = Browser;
        await browser.RefreshCommand.Execute();
        await browser.OpenCommand.Execute(browser.Entries[2]);

        ImportFiles.AddFolder(Root, null, File("b.json", ImportEntryKind.Json, 1), File("new.json", ImportEntryKind.Json, 1));
        await browser.RefreshCommand.Execute();
        Assert.Equal(["b.json", "new.json"], browser.Entries.Select(entry => entry.Name));
        Assert.Equal("b.json", browser.SelectedFile?.Name);

        ImportFiles.AddFolder(Root, null);
        await browser.RefreshCommand.Execute();
        Assert.Null(browser.SelectedFile);
    }

    [Fact]
    public async Task LateAnswerOfAFormerFolderIsIgnored()
    {
        ImportFileBrowserViewModel browser = Browser;
        await browser.RefreshCommand.Execute();
        TaskCompletionSource<Maybe<ImportFolderContent>> late = new();
        ImportFiles.Pending[$@"{Root}\z"] = late;

        Task opening = browser.OpenCommand.Execute(browser.Entries[0]).ToTask(TestContext.Current.CancellationToken);
        await WaitUntil(() => browser.IsLoading);
        await browser.RefreshCommand.Execute();
        late.SetResult(ImportFiles.Folders[$@"{Root}\z"]);
        await opening;

        Assert.Equal((Root, 3, false), (browser.CurrentPath, browser.Entries.Count, browser.IsLoading));
    }

    [Fact]
    public async Task UnreachableServerIsReportedByTheExplorer()
    {
        ImportFiles.Error = new HttpRequestException("Server nicht erreichbar");
        ImportFileBrowserViewModel browser = Browser;

        Assert.Equal("Server nicht erreichbar", (await ReportedError(async () => await browser.RefreshCommand.Execute())).Message);

        ImportFiles.Error = null;
        await browser.RefreshCommand.Execute();
        Assert.Equal((Root, false), (browser.CurrentPath, browser.IsLoading));
    }

    [Fact]
    public async Task ServerFileIsImportedByItsType()
    {
        DataTransferViewModel transfer = Transfer;
        ImportFileBrowserViewModel browser = Browser;
        await browser.RefreshCommand.Execute();
        await AssertCanExecute(transfer.RequestServerImportCommand.CanExecute, false);

        foreach (ImportFileModel file in browser.Entries.Where(entry => !entry.IsFolder).ToArray())
        {
            await browser.OpenCommand.Execute(file);
            await AssertCanExecute(transfer.RequestServerImportCommand.CanExecute, true);
            await transfer.RequestServerImportCommand.Execute();
            Assert.Contains(file.Name, transfer.Question, StringComparison.Ordinal);
            await transfer.ConfirmImportCommand.Execute();
        }

        Assert.Equal([$@"{Root}\a.db"], Spools.LegacyImports);
        Assert.Equal([$@"{Root}\b.json"], Spools.JsonImports);
    }

    [Fact]
    public async Task PriceEditorShowsTheImportedPrice()
    {
        AddFoils(Foil("50", "Matt"));
        Prices.Prices["Matt"] = PriceDefinition.New("Matt", 3.5, 10);
        PriceEditorViewModel prices = Services.GetRequiredService<PriceEditorViewModel>();
        prices.SelectedCategory = "Matt";
        await WaitUntil(() => prices.Price is 3.5);
        DataTransferViewModel transfer = Transfer;
        transfer.Text = Json;
        await transfer.RequestTextImportCommand.Execute();

        Prices.Prices["Matt"] = PriceDefinition.New("Matt", 7, 20);
        await transfer.ConfirmImportCommand.Execute();

        await WaitUntil(() => (prices.SelectedCategory, prices.Price, prices.Lenght) is ("Matt", 7d, 20d));
    }

    [Fact]
    public void TextIsImportedThroughThePage()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        Tab(page, Area).Click();
        Assert.True(Button(page, "Text", "Importieren").HasAttribute("disabled"));

        Panel(page, "Text").QuerySelector("textarea")!.Input(Json);
        page.WaitForAssertion(() => Assert.False(Button(page, "Text", "Importieren").HasAttribute("disabled")));
        Button(page, "Text", "Importieren").Click();
        page.WaitForAssertion(() => Assert.Contains("überschrieben", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        Button(page.Find(Dialog), "Importieren").Click();

        page.WaitForAssertion(() => Assert.Equal([Json], Spools.JsonImports));
        page.WaitForAssertion(() => Assert.Contains("abgeschlossen", Panel(page, Area).TextContent, StringComparison.Ordinal));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(Dialog)));
    }

    [Fact]
    public void LocalFileIsImportedThroughThePage()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("[2]", "Export.json"));
        page.WaitForAssertion(() => Assert.Contains("Export.json", Panel(page, "Datei").TextContent, StringComparison.Ordinal));
        page.WaitForAssertion(() => Assert.False(Button(page, "Datei", "Importieren").HasAttribute("disabled")));
        Button(page, "Datei", "Importieren").Click();
        page.WaitForAssertion(() => page.Find(Dialog));
        Button(page.Find(Dialog), "Importieren").Click();

        page.WaitForAssertion(() => Assert.Equal(["[2]"], Spools.JsonImports));
    }

    [Fact]
    public void ServerFileIsImportedThroughThePage()
    {
        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();
        page.WaitForAssertion(() => Assert.Contains(Root, Panel(page, "Server").TextContent, StringComparison.Ordinal));

        Entry(page, "z").Click();
        page.WaitForAssertion(() => Entry(page, "c.json"));
        Entry(page, "c.json").Click();
        page.WaitForAssertion(() => Assert.False(Button(page, "Server", "Importieren").HasAttribute("disabled")));
        Button(page, "Server", "Importieren").Click();
        page.WaitForAssertion(() => Assert.Contains("c.json", page.Find(Dialog).TextContent, StringComparison.Ordinal));
        Button(page.Find(Dialog), "Importieren").Click();

        page.WaitForAssertion(() => Assert.Equal([$@"{Root}\z\c.json"], Spools.JsonImports));
    }

    [Fact]
    public void MissingImportDirectoryIsNamedOnThePage()
    {
        ImportFiles.Folders.Clear();

        IRenderedComponent<FoilEditor> page = Render<FoilEditor>();

        page.WaitForAssertion(() =>
                              {
                                  string text = Panel(page, "Server").TextContent;
                                  Assert.Contains(Root, text, StringComparison.Ordinal);
                                  Assert.Contains("Ordner nicht verfügbar", text, StringComparison.Ordinal);
                              });
    }

    private static Task Start(DataTransferViewModel transfer) => transfer.ConfirmImportCommand.Execute().ToTask(TestContext.Current.CancellationToken);

    private static IElement Entry(IRenderedComponent<FoilEditor> page, string name)
        => Assert.Single(
                      Panel(page, "Server").QuerySelectorAll("li"),
                      item => string.Equals(item.QuerySelector(".flare-list-item__primary, [class*=primary]")?.TextContent.Trim(), name, StringComparison.Ordinal))
                 .QuerySelector("button")!;

    private static ImportFileEntry File(string name, ImportEntryKind kind, long size)
        => new($@"{Root}\{name}", name, kind, size, kind == ImportEntryKind.Folder ? null : new DateTimeOffset(2026, 12, 30, 14, 5, 0, TimeSpan.Zero));

    private sealed class FakeFile(string name, byte[] content) : IBrowserFile
    {
        public FakeFile(string name, string content)
            : this(name, Encoding.UTF8.GetBytes(content))
        {
        }

        public string Name => name;

        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;

        public long Size => content.Length;

        public string ContentType => "application/json";

        // Fails like the browser file if the caller keeps the default limit.
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
            => Size > maxAllowedSize ? throw new IOException("The file is too large.") : new MemoryStream(content);
    }

    private sealed class FakeDownload : IFlareDownload
    {
        public List<(string Name, string Content, string? Type)> Files { get; } = [];

        public ValueTask DownloadAsync(string filename, string content, string? mimeType = null, bool withBom = false)
        {
            Files.Add((filename, content, mimeType));
            return ValueTask.CompletedTask;
        }

        public ValueTask DownloadCsvAsync(string filename, string csv) => throw new NotSupportedException();

        public ValueTask DownloadBytesAsync(string filename, byte[] bytes, string? mimeType = null) => throw new NotSupportedException();
    }
}
