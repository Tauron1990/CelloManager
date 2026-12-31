// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class InstallationTests
{
    [Theory]
    [InlineData(@"C:\Cello Manager\Versionen\2.10.0\", "1", 1)]
    [InlineData(@"C:\Cello Manager\Versionen\2.10.0", "12", 12)]
    [InlineData(@"C:\Cello Manager\versionen\2.10.0", null, 0)]
    [InlineData(@"C:\Cello Manager\Versionen\2.10.0", "", 0)]
    [InlineData(@"C:\Cello Manager\Versionen\2.10.0", "x", 0)]
    [InlineData(@"C:\Cello Manager\Versionen\2.10.0", "-3", 0)]
    public void ProgramInAVersionFolderIsAnInstallation(string directory, string? startScript, int expected)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Paths of Windows");
        Assert.Equal(new Installation(@"C:\Cello Manager", "2.10.0", expected), Installation.Detect(directory, startScript));
    }

    [Theory]
    [InlineData("/home/karl/Cello Manager/Versionen/2.10.0/", "1", 1)]
    [InlineData("/home/karl/Cello Manager/Versionen/2.10.0", null, 0)]
    public void ProgramInAVersionFolderOfLinuxIsAnInstallation(string directory, string? startScript, int expected)
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Paths of Linux");
        Assert.Equal(new Installation("/home/karl/Cello Manager", "2.10.0", expected), Installation.Detect(directory, startScript));
    }

    [Theory]
    [InlineData(@"C:\Cello\bin\Debug\net11.0\")]
    [InlineData(@"C:\Cello\2.2.0")]
    [InlineData(@"C:\Cello\Versionen\neu")]
    [InlineData(@"C:\Cello\Versionen\2.2")]
    [InlineData(@"C:\Cello\Versionen\2.2.0\bin")]
    [InlineData(@"C:\")]
    public void OtherFoldersAreNoInstallation(string directory) => Assert.Null(Installation.Detect(directory, "1"));

    [Fact]
    public void StateSurvivesWritingAndReading()
    {
        using UpdateTestDirectory directory = new();
        InstallationState state = new(
            "2.2.0",
            "2.1.0",
            new PendingUpdate("2.3.0", UpdateTestDirectory.Since, "Grund mit \"Zeichen\"\nund Zeile"),
            new UpdateResult("2.2.0", UpdateTestDirectory.Since));

        directory.State.Write(state);
        Assert.Equal(state, directory.State.Read());

        InstallationState changed = new("2.3.0", LastUpdate: new UpdateResult("2.3.0", UpdateTestDirectory.Since, "Größe"));
        directory.State.Write(changed);
        Assert.Equal(changed, directory.State.Read());
        Assert.Equal([directory.StatePath], Directory.GetFiles(directory.Versions));
    }

    [Fact]
    public void FirstLineIsReadableForTheStartScript()
    {
        using UpdateTestDirectory directory = new();

        directory.State.Write(new InstallationState("2.10.0", Pending: new PendingUpdate("2.11.0", UpdateTestDirectory.Since)));

        byte[] content = File.ReadAllBytes(directory.StatePath);
        Assert.Equal("2.10.0\r\n"u8.ToArray(), content[..8]);
        Assert.Equal(2, File.ReadAllLines(directory.StatePath).Length);
    }

    [Theory]
    [InlineData("2.2.0", "2.2.0")]
    [InlineData("2.2.0\r\n", "2.2.0")]
    [InlineData(" 2.2.0 \r\n{ broken", "2.2.0")]
    [InlineData("2.2.0\r\nnull", "2.2.0")]
    [InlineData("2.2.0\r\n{\"unknown\":1}", "2.2.0")]
    [InlineData("", null)]
    [InlineData("..\\2.2.0", null)]
    public void OnlyTheActiveVersionIsRequired(string content, string? expected)
    {
        using UpdateTestDirectory directory = new();
        File.WriteAllText(directory.StatePath, content);

        Assert.Equal(expected is null ? null : new InstallationState(expected), directory.State.Read());
    }

    [Fact]
    public void MissingFileMeansNoState()
    {
        using UpdateTestDirectory directory = new();

        Assert.Null(directory.State.Read());
    }

    // An installation by hand replaces the file, so the first line decides.
    [Fact]
    public void ActiveVersionComesFromTheFirstLine()
    {
        using UpdateTestDirectory directory = new();
        directory.State.Write(new InstallationState("2.2.0", "2.1.0"));
        string[] lines = File.ReadAllLines(directory.StatePath);
        File.WriteAllLines(directory.StatePath, ["2.4.0", lines[1]]);

        Assert.Equal("2.4.0", directory.State.Read()?.Active);
    }
}
