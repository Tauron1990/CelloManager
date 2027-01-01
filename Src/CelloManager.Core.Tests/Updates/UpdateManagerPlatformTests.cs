// ReSharper disable All

using System.Reactive.Linq;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateManagerPlatformTests
{
    // The browser may run on another system than the server.
    [Theory]
    [InlineData(true, "cellomanager-starten.sh")]
    [InlineData(false, "CelloManager starten.cmd")]
    public async Task StartScriptOfTheServerIsNamed(bool isLinux, string expected)
    {
        FakeReleaseSource source = new() { Latest = FakeReleaseSource.Release("2.10.0") };
        UpdateManager manager = new(
            new Version(2, 9, 0),
            null,
            isLinux ? ServerPlatform.Linux : ServerPlatform.Windows,
            source,
            new UnavailableInstaller(),
            new NoRestart(),
            new BackgroundWork(),
            TimeProvider.System,
            NullLogger<UpdateManager>.Instance);

        Assert.Equal(expected, (await manager.Status.FirstAsync()).StartScriptName);

        await manager.Check();
        UpdateStatus status = await manager.Status.FirstAsync(status => status.Available is not null).Timeout(TimeSpan.FromSeconds(10));
        Assert.Equal((expected, UpdateObstacle.NotStartedByScript), (status.StartScriptName, status.Obstacle));

        ErrorMessage? error = await manager.Install();
        Assert.Contains($"„{expected}“", error?.Message, StringComparison.Ordinal);
    }

    private sealed class NoRestart : IServerRestart
    {
        public void Restart() => throw new NotSupportedException();
    }
}
