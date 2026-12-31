// ReSharper disable All

using System.Text.RegularExpressions;
using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class ServerPlatformTests
{
    [Fact]
    public void EverySystemHasItsOwnFiles()
    {
        Assert.Equal(("win-x64", "CelloManager.UI.Hosting.exe", "CelloManager starten.cmd"), Names(ServerPlatform.Windows));
        Assert.Equal(("linux-x64", "CelloManager.UI.Hosting", "cellomanager-starten.sh"), Names(ServerPlatform.Linux));
        Assert.Same(OperatingSystem.IsWindows() ? ServerPlatform.Windows : ServerPlatform.Linux, ServerPlatform.Current);

        static (string, string, string) Names(ServerPlatform platform) => (platform.Runtime, platform.ExecutableName, platform.StartScriptName);
    }

    [Theory]
    [InlineData("@echo off\r\nset \"CELLOMANAGER_STARTSKRIPT=12\"\r\n", 12, null)]
    [InlineData("#!/bin/sh\nCELLOMANAGER_STARTSKRIPT=7\nexport CELLOMANAGER_STARTSKRIPT\n", null, 7)]
    [InlineData("# CELLOMANAGER_STARTSKRIPT=7\nrem set \"CELLOMANAGER_STARTSKRIPT=12\"\n", null, null)]
    [InlineData("", null, null)]
    public void NumberIsReadFromTheScriptOfTheSystem(string script, int? windows, int? linux)
    {
        Assert.Equal(windows, ServerPlatform.Windows.ReadScriptNumber(script));
        Assert.Equal(linux, ServerPlatform.Linux.ReadScriptNumber(script));
    }

    [Fact]
    public void DeliveredScriptsHaveTheirNumbers()
    {
        Assert.Equal(1, ServerPlatform.Windows.ReadScriptNumber(RepositoryFile.ReadDeployment(ServerPlatform.Windows.StartScriptName)));
        Assert.Equal(1, ServerPlatform.Linux.ReadScriptNumber(RepositoryFile.ReadDeployment(ServerPlatform.Linux.StartScriptName)));
    }

    // CR LF would break the script, and other characters depend on the settings of the terminal.
    [Theory]
    [InlineData("cellomanager-starten.sh")]
    [InlineData("cellomanager.service")]
    public void FilesForLinuxArePlainAsciiWithLineFeeds(string name)
    {
        string text = RepositoryFile.ReadDeployment(name);

        Assert.All(text, character => Assert.True(character is '\n' or (>= ' ' and <= '~'), $"Character {(int)character}"));
        Assert.EndsWith("\n", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ServiceBelongsToTheUserAndNeverRestartsItself()
    {
        string[] lines = RepositoryFile.ReadDeployment("cellomanager.service").Split('\n');

        Assert.Contains("ExecStart=/bin/sh \"%h/CelloManager/cellomanager-starten.sh\"", lines);
        Assert.Contains("Environment=CELLOMANAGER_DIENST=1", lines);
        Assert.Contains("Restart=no", lines);
        // Starts with the system, because the user manager runs without a login after enable-linger.
        Assert.Contains("WantedBy=default.target", lines);
        Assert.DoesNotContain(lines, line => Regex.IsMatch(line, "^(User|Group)="));
    }
}
