// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class InstallationStartUpTests
{
    private static readonly PendingUpdate Update = new("2.3.0", UpdateTestDirectory.Since);

    // Until then the server rejects every request, so that no booking gets lost by the way back.
    [Fact]
    public async Task FirstStartIsReadyOnlyAfterItsConfirmation()
    {
        using UpdateTestDirectory directory = new();
        directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update));
        InstallationStartUp startUp = CreateFirstStart(directory);
        Assert.False(startUp.IsReady);

        await startUp.StartedAsync(TestContext.Current.CancellationToken);

        Assert.True(startUp.IsReady);
        Assert.Equal("2.3.0", directory.State.Read()?.Active);
    }

    [Fact]
    public async Task UnconfirmedVersionDoesNotBecomeReady()
    {
        using UpdateTestDirectory directory = new();
        directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update with { Failure = "zu langsam" }));
        InstallationStartUp startUp = CreateFirstStart(directory);

        await Assert.ThrowsAsync<InvalidOperationException>(() => startUp.StartedAsync(TestContext.Current.CancellationToken));

        Assert.False(startUp.IsReady);
    }

    // The manager exists before the confirmation, when the file still contains the result of the attempt before.
    [Fact]
    public async Task ConfirmedUpdateReplacesTheEarlierFailureInTheStatus()
    {
        using UpdateTestDirectory directory = new();
        directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update, new UpdateResult("2.3.0", UpdateTestDirectory.Since, "zu langsam")));
        Installation installation = directory.Installation("2.3.0");
        UpdateInstaller installer = CreateInstaller(directory, installation);
        UpdateManager manager = new(new Version(2, 3, 0), installation, ServerPlatform.Windows, new FakeReleaseSource(), installer, new NoRestart(), new BackgroundWork(), TimeProvider.System, NullLogger<UpdateManager>.Instance);
        InstallationStartUp startUp = new(installation, true, installer, manager, TimeProvider.System, NullLogger<InstallationStartUp>.Instance);

        await startUp.StartedAsync(TestContext.Current.CancellationToken);

        UpdateStatus status = await manager.Status.FirstAsync();
        Assert.Equal(("2.3.0", null), (status.LastUpdate?.Version, status.LastUpdate?.Failure));
    }

    private static InstallationStartUp CreateFirstStart(UpdateTestDirectory directory)
    {
        Installation installation = directory.Installation("2.3.0");
        return new InstallationStartUp(installation, true, CreateInstaller(directory, installation), null, TimeProvider.System, NullLogger<InstallationStartUp>.Instance);
    }

    private static UpdateInstaller CreateInstaller(UpdateTestDirectory directory, Installation installation)
        => new(installation, ServerPlatform.Windows, directory.Databases, new FakeReleaseSource(), _ => new FolderSpace("C", long.MaxValue), TimeProvider.System, NullLogger<UpdateInstaller>.Instance);

    private sealed class NoRestart : IServerRestart
    {
        public void Restart()
        {
        }
    }
}
