// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateStartupTests
{
    private static readonly Installation Old = new(@"C:\Cello", "2.2.0", 1);
    private static readonly Installation New = new(@"C:\Cello", "2.3.0", 1);
    private static readonly InstallationState Pending = new("2.2.0", "2.1.0", new PendingUpdate("2.3.0", UpdateTestDirectory.Since));

    [Fact]
    public void WithoutAPendingUpdateTheServerRuns()
    {
        Assert.Equal(StartMode.Normal, UpdateStartup.Decide(null, null, null));
        Assert.Equal(StartMode.Normal, UpdateStartup.Decide(Old, null, null));
        Assert.Equal(StartMode.Normal, UpdateStartup.Decide(Old, new InstallationState("2.2.0"), null));
        Assert.Equal(StartMode.Normal, UpdateStartup.Decide(Old with { StartScript = 0 }, new InstallationState("2.3.0"), null));
    }

    [Fact]
    public void ActiveVersionSupervisesTheFirstStart()
        => Assert.Equal(StartMode.Supervise, UpdateStartup.Decide(Old, Pending, null));

    [Fact]
    public void InterruptedWayBackIsSupervisedToo()
        => Assert.Equal(StartMode.Supervise, UpdateStartup.Decide(Old, Pending with { Pending = Pending.Pending! with { Failure = "x" } }, null));

    [Fact]
    public void PendingVersionRunsOnlyWhenTheSupervisorStartsIt()
    {
        Assert.Equal(StartMode.FirstStart, UpdateStartup.Decide(New, Pending, "2.3.0"));
        Assert.Equal(StartMode.Refuse, UpdateStartup.Decide(New, Pending, null));
        Assert.Equal(StartMode.Refuse, UpdateStartup.Decide(New, Pending, "2.4.0"));
        Assert.Equal(StartMode.Refuse, UpdateStartup.Decide(New, Pending with { Pending = Pending.Pending! with { Failure = "x" } }, "2.3.0"));
    }

    [Fact]
    public void DirectStartIsRefusedWhileAnUpdateIsPending()
    {
        Assert.Equal(StartMode.Refuse, UpdateStartup.Decide(Old with { StartScript = 0 }, Pending, null));
        Assert.Equal(StartMode.Refuse, UpdateStartup.Decide(Old with { Version = "2.1.0" }, Pending, null));
    }

    [Fact]
    public void ConfirmationMakesTheNewVersionActive()
    {
        using UpdateTestDirectory directory = new();
        directory.State.Write(Pending);

        UpdateStartup.Confirm(directory.Installation("2.3.0"), directory.State, UpdateTestDirectory.Since.AddMinutes(1));

        Assert.Equal(new InstallationState("2.3.0", "2.2.0", null, new UpdateResult("2.3.0", UpdateTestDirectory.Since.AddMinutes(1))), directory.State.Read());
    }

    // The supervisor may already have given up; a late confirmation must not undo that.
    [Fact]
    public void FailedVersionCannotBeConfirmed()
    {
        using UpdateTestDirectory directory = new();
        InstallationState failed = Pending with { Pending = Pending.Pending! with { Failure = "zu langsam" } };
        directory.State.Write(failed);

        Assert.Throws<InvalidOperationException>(() => UpdateStartup.Confirm(directory.Installation("2.3.0"), directory.State, UpdateTestDirectory.Since));

        Assert.Equal(failed, directory.State.Read());
    }
}
