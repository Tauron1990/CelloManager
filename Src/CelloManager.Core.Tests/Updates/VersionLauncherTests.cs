// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

/// <summary>Uses a shell script in place of the new version.</summary>
public sealed class VersionLauncherTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task VersionGetsItsArgumentsAndCanBeStopped()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Windows sends the event for the end to all programs of the window itself");
        using UpdateTestDirectory directory = new();
        string output = Path.Combine(directory.Root, "ausgabe.txt");
        string program = Path.Combine(directory.Versions, "2.3.0", "CelloManager.UI.Hosting");
        Directory.CreateDirectory(Path.GetDirectoryName(program)!);
        File.WriteAllText(program, "#!/bin/sh\ntrap 'exit 7' TERM\necho \"$CELLOMANAGER_ERSTSTART $2\" >\"$1\"\nwhile :; do sleep 0.1; done\n");
        File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        using IVersionProcess process = new VersionLauncher(directory.Installation()).Start("2.3.0", [output, "mit  Leerzeichen"]);
        while (!File.Exists(output) || File.ReadAllText(output).Length == 0) await Task.Delay(50, TestContext.Current.CancellationToken);
        process.Stop();

        Assert.Equal(7, await process.Exit.WaitAsync(Limit, TestContext.Current.CancellationToken));
        Assert.Equal("2.3.0 mit  Leerzeichen\n", File.ReadAllText(output));

        // The version may end by itself at the same moment.
        process.Stop();
    }
}
