// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateSupervisorReplacedStateTests
{
    private static readonly PendingUpdate Update = new("2.3.0", UpdateTestDirectory.Since);

    // Someone unpacks a newer ZIP over the folder while the confirmed version still runs.
    [Fact]
    public async Task StateReplacedByHandAfterTheConfirmationRestoresNothing()
    {
        using UpdateTestDirectory directory = new();
        directory.WriteDatabase("spools.db", "vorher");
        directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update));
        FakeProcess process = new();
        UpdateSupervisor supervisor = new(directory.State, directory.Backup, new FakeLauncher(process), _ => { }, TimeSpan.FromMinutes(1));

        Task<int> run = supervisor.Run([], TestContext.Current.CancellationToken);
        directory.State.Write(new InstallationState("2.3.0", "2.2.0"));
        await Task.Delay(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        directory.WriteDatabase("spools.db", "neue Buchung");
        File.WriteAllText(directory.StatePath, "2.4.0\r\n");
        process.Result.SetResult(-1);

        Assert.Equal(-1, await run.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
        Assert.Equal("neue Buchung", directory.ReadDatabase("spools.db"));
        Assert.Equal("2.4.0", directory.State.Read()?.Active);
    }

    private sealed class FakeLauncher(IVersionProcess process) : IVersionLauncher
    {
        public IVersionProcess Start(string version, IReadOnlyList<string> arguments) => process;
    }

    private sealed class FakeProcess : IVersionProcess
    {
        public TaskCompletionSource<int> Result { get; } = new();

        public Task<int> Exit => Result.Task;

        public void Stop()
        {
        }

        public void Kill() => Result.TrySetResult(-1);

        public void Dispose()
        {
        }
    }
}
