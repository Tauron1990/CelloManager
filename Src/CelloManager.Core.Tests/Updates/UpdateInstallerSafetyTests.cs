// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateInstallerSafetyTests
{
    [Fact]
    public async Task VersionThatIsNotTheActiveOneRemovesNothing()
    {
        using UpdateTestDirectory directory = new();
        foreach (string version in new[] { "2.1.0", "2.2.0", "2.3.0" })
        {
            directory.AddVersion(version);
        }

        directory.State.Write(new InstallationState("2.3.0", "2.2.0"));

        await Installer(directory, "2.2.0", new FakeReleaseSource(), long.MaxValue).CleanUp();

        Assert.Equal(["2.1.0", "2.2.0", "2.3.0"], directory.VersionFolders);
    }

    // The way back writes a second copy while the backup and the changed database still exist.
    [Theory]
    [InlineData(8_000_000, 0)]
    [InlineData(11_000_000, 1)]
    public async Task SpaceForTheWayBackIsCheckedBeforeTheDownload(long freeSpace, int downloads)
    {
        using UpdateTestDirectory directory = new();
        File.WriteAllBytes(Path.Combine(directory.Databases, "spools.db"), new byte[5_000_000]);
        directory.State.Write(new InstallationState("2.2.0"));
        FakeReleaseSource source = new() { Package = [1, 2, 3] };

        await Assert.ThrowsAsync<UpdateException>(
            () => Installer(directory, "2.2.0", source, freeSpace).Prepare(FakeReleaseSource.Release("2.3.0", size: 3), (_, _) => { }, TestContext.Current.CancellationToken));

        Assert.Equal(downloads, source.Downloads);
    }

    private static UpdateInstaller Installer(UpdateTestDirectory directory, string version, FakeReleaseSource source, long freeSpace)
        => new(directory.Installation(version), ServerPlatform.Windows, directory.Databases, source, _ => new FolderSpace("C", freeSpace), TimeProvider.System, NullLogger<UpdateInstaller>.Instance);
}
