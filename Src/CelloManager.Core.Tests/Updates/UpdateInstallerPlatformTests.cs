// ReSharper disable All

using System.IO.Compression;
using System.Security.Cryptography;
using CelloManager.Core.Logic.Updates;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateInstallerPlatformTests : IDisposable
{
    private readonly UpdateTestDirectory _directory = new();
    private readonly FakeReleaseSource _source = new();

    public UpdateInstallerPlatformTests() => _directory.State.Write(new InstallationState("2.9.0"));

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task PackageForLinuxIsInstalledOnLinux()
    {
        await Prepare(ServerPlatform.Linux, Package(ServerPlatform.Linux));

        Assert.Equal("neu", File.ReadAllText(Path.Combine(_directory.Versions, "2.10.0", "CelloManager.UI.Hosting")));
        Assert.Equal("2.10.0", _directory.State.Read()?.Pending?.Version);
        // Neither the running script nor the template of the service is replaced.
        Assert.Empty(Directory.GetFiles(_directory.Root));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PackageOfTheOtherSystemIsRejected(bool isLinux)
    {
        (ServerPlatform own, ServerPlatform other) = isLinux ? (ServerPlatform.Linux, ServerPlatform.Windows) : (ServerPlatform.Windows, ServerPlatform.Linux);

        await Assert.ThrowsAsync<UpdateException>(() => Prepare(own, Package(other)));

        AssertUnchanged();
    }

    // Protects against a release whose label was lost.
    [Fact]
    public async Task PackageForLinuxWithANewerStartScriptIsRejected()
    {
        UpdateException error = await Assert.ThrowsAsync<UpdateException>(() => Prepare(ServerPlatform.Linux, Package(ServerPlatform.Linux, startScript: 2)));

        Assert.Contains("Hand", error.Message, StringComparison.Ordinal);
        AssertUnchanged();
    }

    // The ZIP contains no permissions, and the previous version starts the new one directly.
    [Fact]
    public async Task InstalledProgramCanBeExecuted()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no permission to execute");
        await Prepare(ServerPlatform.Linux, Package(ServerPlatform.Linux));

        UnixFileMode mode = File.GetUnixFileMode(Path.Combine(_directory.Versions, "2.10.0", "CelloManager.UI.Hosting"));
        Assert.True(mode.HasFlag(UnixFileMode.UserExecute | UnixFileMode.UserRead));
        Assert.False(File.GetUnixFileMode(Path.Combine(_directory.Versions, "2.10.0", "wwwroot", "index.html")).HasFlag(UnixFileMode.UserExecute));
    }

    // The program needs a little space, the copies of the databases 10 MB.
    [Theory]
    [InlineData("a", 9_000_000, "a", 9_000_000, false)]
    [InlineData("a", 11_000_000, "a", 11_000_000, true)]
    [InlineData("a", 1_000_000, "b", 11_000_000, true)]
    [InlineData("a", 11_000_000, "b", 9_000_000, false)]
    [InlineData("a", 10, "b", 11_000_000, false)]
    public async Task SpaceIsCheckedOnTheFileSystemsOfProgramAndData(string program, long programSpace, string data, long dataSpace, bool isEnough)
    {
        File.WriteAllBytes(Path.Combine(_directory.Databases, "spools.db"), new byte[5_000_000]);
        Dictionary<string, FolderSpace> spaces = new() { [_directory.Root] = new(program, programSpace), [_directory.Databases] = new(data, dataSpace) };

        Task prepare = Prepare(ServerPlatform.Windows, Package(ServerPlatform.Windows), folder => spaces[folder]);

        if(isEnough) await prepare;
        else Assert.Contains("Speicherplatz", (await Assert.ThrowsAsync<UpdateException>(() => prepare)).Message, StringComparison.Ordinal);
        Assert.Equal(isEnough ? 1 : 0, _source.Downloads);
    }

    private void AssertUnchanged()
    {
        Assert.Equal(new InstallationState("2.9.0"), _directory.State.Read());
        Assert.Empty(_directory.VersionFolders);
    }

    private Task Prepare(ServerPlatform platform, byte[] package, Func<string, FolderSpace>? space = null)
    {
        _source.Package = package;
        UpdateInstaller installer = new(
            _directory.Installation("2.9.0"),
            platform,
            _directory.Databases,
            _source,
            space ?? (_ => new FolderSpace("a", long.MaxValue)),
            TimeProvider.System,
            NullLogger<UpdateInstaller>.Instance);
        ReleaseInfo release = FakeReleaseSource.Release("2.10.0", size: package.Length, sha256: Convert.ToHexString(SHA256.HashData(package)));
        return installer.Prepare(release, (_, _) => { }, TestContext.Current.CancellationToken);
    }

    private static byte[] Package(ServerPlatform platform, int startScript = 1)
    {
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, true))
        {
            Add(archive, platform.StartScriptName, platform == ServerPlatform.Linux ? $"#!/bin/sh\nCELLOMANAGER_STARTSKRIPT={startScript}\n" : $"set \"CELLOMANAGER_STARTSKRIPT={startScript}\"\r\n");
            Add(archive, "cellomanager.service", "[Unit]\n");
            Add(archive, "Versionen/2.10.0/" + platform.ExecutableName, "neu");
            Add(archive, "Versionen/2.10.0/wwwroot/index.html", "<html>");
        }

        return stream.ToArray();

        static void Add(ZipArchive archive, string name, string content)
        {
            using StreamWriter writer = new(archive.CreateEntry(name).Open());
            writer.Write(content);
        }
    }
}
