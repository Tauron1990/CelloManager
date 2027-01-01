// ReSharper disable All
using System.Diagnostics;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class ImportFileTests : IDisposable
{
    private const string Json = """[{"Name":"50","Category":"Matt","Amount":2,"NeedAmount":3}]""";
    private readonly string _first;
    private readonly string _outside;
    private readonly ImportFileResolver _resolver;

    private readonly string _root = Directory.CreateTempSubdirectory("CelloManager.Import-").FullName;
    private readonly string _second;

    public ImportFileTests()
    {
        _first = Directory.CreateDirectory(Path.Combine(_root, "first")).FullName;
        _second = Directory.CreateDirectory(Path.Combine(_root, "second")).FullName;
        // Shares the prefix of a permitted directory on purpose.
        _outside = Directory.CreateDirectory(Path.Combine(_root, "first-outside")).FullName;
        _resolver = new ImportFileResolver([_first, _second]);
    }

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void DefaultListContainsTheImportDirectoryBelowDocuments()
    {
        string expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify), "CelloManager", "Import");

        Assert.Equal([expected], new ImportFileResolver().AllowedDirectories);
        Assert.Equal([expected], new ImportFileResolver([" "]).AllowedDirectories);
    }

    [Fact]
    public void RelativeConfiguredDirectoryIsRejected() => Assert.Throws<ArgumentException>(() => new ImportFileResolver(["import"]));

    [Fact]
    public void RelativePathIsSearchedInAllDirectoriesInOrder()
    {
        string onlySecond = Write(_second, "a.json");
        Assert.Equal(onlySecond, _resolver.Resolve("a.json", ".json").FullPath);

        string alsoFirst = Write(_first, "a.json");
        Assert.Equal(alsoFirst, _resolver.Resolve("a.json", ".json").FullPath);
    }

    [Fact]
    public void AbsolutePathIsAcceptedInEveryDirectoryAndSubdirectory()
    {
        string nested = Write(Directory.CreateDirectory(Path.Combine(_second, "sub")).FullName, "b.JSON");

        Assert.Equal(nested, _resolver.Resolve($" {nested} ", ".json").FullPath);
    }

    [Fact]
    public void PathsOutsideOfTheListAreRejected()
    {
        string outside = Write(_outside, "c.json");

        Assert.Null(_resolver.Resolve(outside, ".json").FullPath);
        Assert.Null(_resolver.Resolve(Path.Combine("..", "first-outside", "c.json"), ".json").FullPath);
        Assert.Null(_resolver.Resolve("bad\0.json", ".json").FullPath);
    }

    [Fact]
    public void UncPathIsRejectedWithoutContactingTheHost()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Network paths of Windows");
        ImportFileResult result = _resolver.Resolve(@"\\cello-manager.invalid\share\c.json", ".json");

        Assert.Equal("outside of the permitted directories", result.RejectionReason);
    }

    [Fact]
    public void UnexpectedExtensionIsRejected()
    {
        string file = Write(_first, "d.txt");

        Assert.Null(_resolver.Resolve(file, ".json").FullPath);
    }

    [Fact]
    public void JunctionLeavingThePermittedDirectoryIsRejected()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Junctions exist on Windows only");
        Write(_outside, "e.json");
        string link = Path.Combine(_first, "link");
        using (Process process = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, _outside]) { CreateNoWindow = true })!)
        {
            process.WaitForExit();
        }

        Assert.True(File.Exists(Path.Combine(link, "e.json")));
        Assert.Equal("path contains a link", new ImportFileResolver([_first]).Resolve(@"link\e.json", ".json").RejectionReason);
        Directory.Delete(link);
    }

    [Fact]
    public Task JsonImportReadsPermittedFileAndReleasesIt() => WithManager(async manager =>
                                                                           {
                                                                               string file = Write(_second, "f.json");

                                                                               Assert.Null(await manager.ImportFromJson("f.json"));
                                                                               Assert.True(await manager.Exist("50", "Matt"));
                                                                               File.Delete(file);
                                                                           });

    [Fact]
    public Task JsonImportStillAcceptsInlineContent() => WithManager(async manager =>
                                                                     {
                                                                         Assert.Null(await manager.ImportFromJson(" " + Json));
                                                                         Assert.True(await manager.Exist("50", "Matt"));
                                                                     });

    [Fact]
    public Task MissingAndForbiddenFilesAreIndistinguishable() => WithManager(async manager =>
                                                                              {
                                                                                  string forbiddenJson = Write(_outside, "g.json");
                                                                                  string forbiddenDb = Write(_outside, "g.db");

                                                                                  ErrorMessage? missing = await manager.ImportFromJson("missing.json");
                                                                                  Assert.NotNull(missing);
                                                                                  Assert.Equal(missing, await manager.ImportFromJson(forbiddenJson));
                                                                                  Assert.Equal(missing, await manager.ImportFromLegacy(forbiddenDb));
                                                                                  Assert.Equal(missing, await manager.ImportFromLegacy("missing.db"));
                                                                                  Assert.False(await manager.Exist("50", "Matt"));
                                                                              });

    [Fact]
    public Task LegacyImportReadsWriteProtectedDatabaseAndReleasesIt() => WithManager(async manager =>
                                                                                      {
                                                                                          string file = Path.Combine(_first, "App.db");
                                                                                          await CreateLegacyDatabase(file);
                                                                                          File.SetAttributes(file, FileAttributes.ReadOnly);

                                                                                          Assert.Null(await manager.ImportFromLegacy(file));
                                                                                          Assert.True(await manager.Exist("60", "Glanz"));
                                                                                          File.SetAttributes(file, FileAttributes.Normal);
                                                                                          File.Delete(file);
                                                                                      });

    private static string Write(string directory, string name)
    {
        string path = Path.Combine(directory, name);
        File.WriteAllText(path, Json);
        return path;
    }

    private static async Task CreateLegacyDatabase(string path)
    {
        await using SqliteConnection connection = new($"Data Source={path};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
                              CREATE TABLE CelloSpools (Id INTEGER PRIMARY KEY, Timestamp TEXT NOT NULL, Name TEXT NOT NULL, Type TEXT NOT NULL, Amount INTEGER NOT NULL, Neededamount INTEGER NOT NULL);
                              INSERT INTO CelloSpools VALUES (1, '2020-01-01 00:00:00', '60', 'Glanz', 4, 6);
                              """;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private async Task WithManager(Func<SpoolManager, Task> test)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using ServiceProvider services = new ServiceCollection()
                                               // ReSharper disable once AccessToDisposedClosure
                                              .AddDbContext<SpoolDataBase>(options => options.UseSqlite(connection))
                                              .BuildServiceProvider();
        DataOperationManager operations = new(NullLogger<DataOperationManager>.Instance, services.GetRequiredService<IServiceScopeFactory>());
        try
        {
            using SpoolRepository repository = new(new ErrorDispatcher(NullLoggerFactory.Instance), operations, NullLogger<SpoolRepository>.Instance);
            await repository.Init();
            SpoolManager manager = new(repository, new FixedStockHistory(), _resolver, NullLogger<SpoolManager>.Instance);
            await test(manager);
        }
        finally
        {
            await operations.Shutdown();
        }
    }
}