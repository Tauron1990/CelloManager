// ReSharper disable All

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateInstallerTests : IDisposable
{
    private const string Exe = "Versionen/2.10.0/CelloManager.UI.Hosting.exe";
    private const string Index = "Versionen/2.10.0/wwwroot/index.html";
    private const string Script = "CelloManager starten.cmd";

    private readonly UpdateTestDirectory _directory = new();
    private readonly FakeReleaseSource _source = new();
    private readonly List<(UpdateStep Step, int Progress)> _steps = [];
    private long _freeSpace = long.MaxValue;

    public UpdateInstallerTests()
    {
        _directory.AddVersion("2.9.0");
        _directory.State.Write(Before);
    }

    private static InstallationState Before { get; } = new("2.9.0", "2.8.0", null, new UpdateResult("2.9.0", UpdateTestDirectory.Since.AddDays(-9)));

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task CompletePackageIsUnpackedAndMarkedAsPending()
    {
        await Prepare(Package());

        Assert.Equal(["2.10.0", "2.9.0"], _directory.VersionFolders);
        Assert.Equal("neu", File.ReadAllText(Path.Combine(_directory.Versions, "2.10.0", "CelloManager.UI.Hosting.exe")));
        Assert.Equal("<html>", File.ReadAllText(Path.Combine(_directory.Versions, "2.10.0", "wwwroot", "index.html")));
        Assert.Equal(Before with { Pending = new PendingUpdate("2.10.0", UpdateTestDirectory.Since) }, _directory.State.Read());
        Assert.Equal([UpdateStep.Downloading, UpdateStep.Verifying, UpdateStep.Extracting], _steps.Select(step => step.Step).Distinct());
        Assert.Contains((UpdateStep.Downloading, 50), _steps);
    }

    // The start script is running, and the user may have changed the settings.
    [Fact]
    public async Task OtherFilesOfTheInstallationStayUnchanged()
    {
        File.WriteAllText(Path.Combine(_directory.Root, Script), "altes Skript");
        File.WriteAllText(Path.Combine(_directory.Root, "appsettings.json"), "{}");

        await Prepare(Package(("appsettings.json", "{ \"falsch\": 1 }")));

        Assert.Equal("altes Skript", File.ReadAllText(Path.Combine(_directory.Root, Script)));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(_directory.Root, "appsettings.json")));
        Assert.Equal("2.9.0", File.ReadAllText(Path.Combine(_directory.Versions, "2.9.0", "CelloManager.UI.Hosting.exe")));
        Assert.Equal([Script, "appsettings.json"], Directory.GetFiles(_directory.Root).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task LeftoversOfAnEarlierAttemptAreReplaced()
    {
        File.WriteAllText(Path.Combine(_directory.AddVersion("2.10.0"), "alt.dll"), "alt");

        await Prepare(Package());

        Assert.False(File.Exists(Path.Combine(_directory.Versions, "2.10.0", "alt.dll")));
        Assert.True(File.Exists(Path.Combine(_directory.Versions, "2.10.0", "wwwroot", "index.html")));
    }

    [Fact]
    public async Task WrongChecksumDiscardsTheDownload()
    {
        await AssertRejected(Package(), sha256: new string('a', 64));

        // A new attempt is possible.
        await Prepare(Package());
        Assert.NotNull(_directory.State.Read()?.Pending);
    }

    [Fact]
    public async Task InterruptedDownloadLeavesNothingBehind()
    {
        _source.DownloadError = new HttpRequestException("reset");
        await AssertRejected(Package());

        _source.DownloadError = null;
        await Prepare(Package());
    }

    [Fact]
    public async Task WriteProtectionIsReported()
    {
        _source.DownloadError = new UnauthorizedAccessException("denied");

        await AssertRejected(Package());
    }

    [Theory]
    [InlineData("../../../../ausserhalb.txt")]
    [InlineData("Versionen/2.10.0/../../../../../ausserhalb.txt")]
    [InlineData("..\\..\\..\\..\\ausserhalb.txt")]
    public async Task EntryOutsideOfTheTargetFolderIsRejected(string entry)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() || !entry.Contains('\\'), "On Linux a backslash is part of the name");
        await AssertRejected(Package((entry, "böse")));

        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(_directory.Root)!, "ausserhalb.txt", SearchOption.AllDirectories));
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "ausserhalb.txt")));
    }

    [Theory]
    [InlineData(Exe)]
    [InlineData(Index)]
    [InlineData(Script)]
    public async Task IncompletePackageIsRejected(string missing) => await AssertRejected(Package(without: missing));

    [Fact]
    public async Task FileThatIsNoZipIsRejected() => await AssertRejected("kein ZIP"u8.ToArray());

    // Protects against a release whose marker in the notes was lost.
    [Fact]
    public async Task PackageWithANewerStartScriptIsRejected()
    {
        UpdateException error = await AssertRejected(Package(startScript: 2));

        Assert.Contains("Hand", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingSpaceIsNoticedBeforeTheDownload()
    {
        byte[] package = Package();
        _freeSpace = package.Length;

        UpdateException error = await AssertRejected(package);

        Assert.Contains("Speicherplatz", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, _source.Downloads);
    }

    // The backup needs space on the drive of the databases.
    [Fact]
    public async Task SizeOfTheDatabasesIsTakenIntoAccount()
    {
        byte[] package = Package();
        File.WriteAllBytes(Path.Combine(_directory.Databases, "spools.db"), new byte[5_000_000]);
        _freeSpace = 4_000_000;

        await AssertRejected(package);

        Assert.Equal(0, _source.Downloads);
    }

    [Fact]
    public async Task CleanUpKeepsTheRunningAndThePreviousVersion()
    {
        foreach (string version in new[] { "2.7.0", "2.8.0", "2.10.0", "10.0.0" })
        {
            _directory.AddVersion(version);
        }

        string own = Directory.CreateDirectory(Path.Combine(_directory.Versions, "Notizen")).FullName;

        await Installer().CleanUp();

        Assert.Equal(["2.8.0", "2.9.0", "Notizen"], _directory.VersionFolders);
        Assert.True(File.Exists(_directory.StatePath));
        Assert.True(Directory.Exists(own));
    }

    // An installation by hand does not record the previous version.
    [Fact]
    public async Task CleanUpKeepsTheNextLowerVersionIfThePreviousOneIsUnknown()
    {
        _directory.State.Write(new InstallationState("2.10.0"));
        foreach (string version in new[] { "2.7.0", "2.10.0" })
        {
            _directory.AddVersion(version);
        }

        await Installer("2.10.0").CleanUp();

        Assert.Equal(["2.10.0", "2.9.0"], _directory.VersionFolders);
    }

    [Fact]
    public async Task CleanUpRemovesLeftoversOfAnInterruptedUpdate()
    {
        _source.DownloadError = new HttpRequestException("reset");
        string[] before = Directory.GetFileSystemEntries(_directory.Versions);
        string? staging = null;
        try
        {
            await Installer().Prepare(Register(Package()), (_, _) => staging ??= Directory.GetFileSystemEntries(_directory.Versions).Except(before).FirstOrDefault(), TestContext.Current.CancellationToken);
        }
        catch (UpdateException)
        {
        }

        Assert.NotNull(staging);
        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, "paket.zip"), "Rest");

        await Installer().CleanUp();

        Assert.False(Directory.Exists(staging));
    }

    [Fact]
    public async Task ProblemsOfTheCleanUpAreOnlyLogged()
    {
        _directory.AddVersion("2.6.0");
        _directory.AddVersion("2.7.0");
        using (new FileStream(Path.Combine(_directory.Versions, "2.6.0", "CelloManager.UI.Hosting.exe"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Installer().CleanUp();
        }

        Assert.DoesNotContain("2.7.0", _directory.VersionFolders);
        Assert.Contains("2.9.0", _directory.VersionFolders);
    }

    [Fact]
    public void LastUpdateComesFromTheState() => Assert.Equal(Before.LastUpdate, Installer().LastUpdate);

    private async Task<UpdateException> AssertRejected(byte[] package, string? sha256 = null)
    {
        string[] before = [.. Directory.GetFileSystemEntries(_directory.Root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)];

        UpdateException error = await Assert.ThrowsAsync<UpdateException>(() => Prepare(package, sha256));

        Assert.False(string.IsNullOrWhiteSpace(error.Message));
        Assert.Equal(before, Directory.GetFileSystemEntries(_directory.Root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal));
        Assert.Equal(Before, _directory.State.Read());
        return error;
    }

    private Task Prepare(byte[] package, string? sha256 = null)
        => Installer().Prepare(Register(package, sha256), (step, progress) => _steps.Add((step, progress)), TestContext.Current.CancellationToken);

    private ReleaseInfo Register(byte[] package, string? sha256 = null)
    {
        _source.Package = package;
        return FakeReleaseSource.Release("2.10.0", size: package.Length, sha256: sha256 ?? Convert.ToHexString(SHA256.HashData(package)));
    }

    private UpdateInstaller Installer(string version = "2.9.0")
        => new(_directory.Installation(version), ServerPlatform.Windows, _directory.Databases, _source, _ => new FolderSpace("C", _freeSpace), new FixedTime(), NullLogger<UpdateInstaller>.Instance);

    private static byte[] Package((string Name, string Content)? extra = null, string? without = null, int startScript = 1)
    {
        (string Name, string Content)[] files =
        [
            (Script, $"@echo off\r\nset \"CELLOMANAGER_STARTSKRIPT={startScript}\"\r\n"),
            ("LIESMICH.txt", "Anleitung"),
            ("Versionen/aktiv.txt", "2.10.0\r\n"),
            (Exe, "neu"),
            (Index, "<html>"),
        ];
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, true))
        {
            foreach ((string name, string content) in extra is { } added ? files.Append(added) : files)
            {
                if(name == without) continue;
                using Stream entry = archive.CreateEntry(name).Open();
                entry.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return stream.ToArray();
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => UpdateTestDirectory.Since;
    }
}
