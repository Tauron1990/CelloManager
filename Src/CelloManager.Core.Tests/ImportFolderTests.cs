// ReSharper disable All

using System.Diagnostics;
using System.Reactive;
using CelloManager.Core.Logic.Foil;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests;

/// <summary>Covers the listing of the permitted import directories.</summary>
public sealed class ImportFolderTests : IDisposable
{
    private readonly string _first;
    private readonly string _missing;
    private readonly string _outside;
    private readonly ImportFileResolver _resolver;
    private readonly string _root = Directory.CreateTempSubdirectory("CelloManager.Folders-").FullName;

    public ImportFolderTests()
    {
        _first = Directory.CreateDirectory(Path.Combine(_root, "first")).FullName;
        // Shares the prefix of a permitted directory on purpose.
        _outside = Directory.CreateDirectory(Path.Combine(_root, "first-outside")).FullName;
        _missing = Path.Combine(_root, "missing");
        _resolver = new ImportFileResolver([_first, _missing]);
    }

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public async Task OverviewNamesEveryPermittedDirectory()
    {
        ImportFolderContent overview = await Content(null);

        Assert.Null(overview.Path);
        Assert.Null(overview.ParentPath);
        Assert.Equal([_first, _missing], overview.Entries.Select(entry => entry.Path));
        Assert.All(overview.Entries, entry => Assert.Equal((entry.Path, ImportEntryKind.Folder), (entry.Name, entry.Kind)));
    }

    [Fact]
    public async Task FolderListsSubfoldersAndImportableFilesOnly()
    {
        Directory.CreateDirectory(Path.Combine(_first, "Alte Daten"));
        string json = Write(_first, "Export ä.JSON", "12345");
        Write(_first, "App.db");
        Write(_first, "notes.txt");
        Write(_first, "App.db-wal");

        ImportFolderContent content = await Content(_first);

        Assert.Equal(_first, content.Path);
        Assert.Null(content.ParentPath);
        Assert.Equal(
            [("Alte Daten", ImportEntryKind.Folder), ("App.db", ImportEntryKind.LegacyDatabase), ("Export ä.JSON", ImportEntryKind.Json)],
            content.Entries.OrderBy(entry => entry.Name, StringComparer.Ordinal).Select(entry => (entry.Name, entry.Kind)));
        ImportFileEntry file = content.Entries.Single(entry => entry.Kind == ImportEntryKind.Json);
        Assert.Equal((json, 5L), (file.Path, file.Size));
        Assert.Equal(File.GetLastWriteTimeUtc(json), file.Modified?.UtcDateTime);
    }

    [Fact]
    public async Task SubfolderNamesItsParentAndItsFilesCanBeImported()
    {
        string sub = Directory.CreateDirectory(Path.Combine(_first, "a", "b")).FullName;
        Write(sub, "c.json");

        ImportFolderContent content = await Content(sub + Path.DirectorySeparatorChar);

        Assert.Equal((sub, Path.Combine(_first, "a")), (content.Path, content.ParentPath));
        Assert.Equal(_first, (await Content(content.ParentPath)).ParentPath);
        Assert.NotNull(_resolver.Resolve(Assert.Single(content.Entries).Path, ".json").FullPath);
    }

    [Fact]
    public async Task ForbiddenAndMissingFoldersAreIndistinguishable()
    {
        string file = Write(_first, "file.json");
        string[] paths =
        [
            _outside, _root, Path.Combine(_first, ".."), Path.Combine(_first, "..", "first-outside"), Path.GetPathRoot(_root)!,
            _missing, Path.Combine(_first, "nothing"), file, "", " ", "first", "bad\0path", new string('x', 40000),
        ];

        ImportFileManager manager = new(_resolver, NullLogger<ImportFileManager>.Instance);
        foreach (string path in paths)
        {
            Assert.True(await manager.GetContent(path) is Unit, path);
        }
    }

    [Fact]
    public void UncPathIsRejectedWithoutContactingTheHost()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Network paths of Windows");
        Assert.Equal("outside of the permitted directories", _resolver.ListFolder(@"\\cello-manager.invalid\share").RejectionReason);
    }

    [Fact]
    public async Task JunctionIsNeitherListedNorOpened()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Junctions exist on Windows only");
        Write(Directory.CreateDirectory(Path.Combine(_outside, "sub")).FullName, "secret.json");
        string link = Path.Combine(_first, "link");
        using (Process process = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, _outside]) { CreateNoWindow = true })!)
        {
            process.WaitForExit();
        }

        Assert.True(Directory.Exists(Path.Combine(link, "sub")));
        Assert.Empty((await Content(_first)).Entries);
        Assert.Equal("path contains a link", _resolver.ListFolder(link).RejectionReason);
        Assert.Equal("path contains a link", _resolver.ListFolder(Path.Combine(link, "sub")).RejectionReason);
        Directory.Delete(link);
    }

    private static string Write(string directory, string name, string content = "[]")
    {
        string path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    private async Task<ImportFolderContent> Content(string? path)
        => await new ImportFileManager(_resolver, NullLogger<ImportFileManager>.Instance).GetContent(path) is ImportFolderContent content
            ? content
            : throw new InvalidOperationException($"The folder '{path}' is not available.");
}
