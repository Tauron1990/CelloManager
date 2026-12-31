// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class FolderSpaceTests
{
    [Fact]
    public void FoldersOnTheSameFileSystemShareTheirSpace()
    {
        using UpdateTestDirectory directory = new();

        FolderSpace program = FolderSpace.Measure(directory.Root);
        FolderSpace databases = FolderSpace.Measure(directory.Databases);

        Assert.Equal(program.FileSystem, databases.FileSystem);
        Assert.InRange(program.Available, 1, long.MaxValue - 1);
    }

    // The folder of the databases is only created by the first start.
    [Fact]
    public void MissingFolderIsMeasuredWhereItWillBeCreated()
    {
        using UpdateTestDirectory directory = new();

        FolderSpace missing = FolderSpace.Measure(Path.Combine(directory.Root, "fehlt", "noch"));

        Assert.Equal(FolderSpace.Measure(directory.Root).FileSystem, missing.FileSystem);
        Assert.InRange(missing.Available, 1, long.MaxValue - 1);
    }

    [Fact]
    public void FileSystemsOfLinuxAreDistinguished()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Uses folders of Linux");

        FolderSpace root = FolderSpace.Measure("/etc");
        FolderSpace memory = FolderSpace.Measure("/dev/shm/fehlt");

        Assert.NotEqual(root.FileSystem, memory.FileSystem);
        Assert.Equal(new DriveInfo("/dev/shm").TotalSize >= memory.Available, true);
    }

    [Fact]
    public void NetworkPathOfWindowsIsNeverAnObstacle()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Network paths of Windows");

        Assert.Equal(long.MaxValue, FolderSpace.Measure(@"\\server.invalid\cello\Daten").Available);
    }
}
