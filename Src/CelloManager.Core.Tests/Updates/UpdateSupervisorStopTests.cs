// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

/// <summary>On Linux a signal may reach only the supervisor, which has to pass it on to the version it started.</summary>
public sealed class UpdateSupervisorStopTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);
    private static readonly PendingUpdate Update = new("2.3.0", UpdateTestDirectory.Since);

    private readonly UpdateTestDirectory _directory = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly List<string> _messages = [];

    public UpdateSupervisorStopTests()
    {
        _directory.WriteDatabase("spools.db", "vorher");
        _directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update));
    }

    public void Dispose()
    {
        _stopping.Dispose();
        _directory.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(143)]
    public async Task StopDuringTheFirstStartLeavesTheUpdatePending(int exitCode)
    {
        FakeProcess process = new(exitCode);
        Task<int> run = Run(process);
        Assert.False(run.IsCompleted);

        _stopping.Cancel();

        Assert.Equal(0, await run.WaitAsync(Limit, TestContext.Current.CancellationToken));
        Assert.Equal((1, false), (process.Stops, process.IsKilled));
        Assert.Equal(new InstallationState("2.2.0", "2.1.0", Update), _directory.State.Read());
        Assert.Empty(_messages);
    }

    // The supervisor stays the parent until the next start of the script.
    [Fact]
    public async Task StopReachesTheConfirmedVersion()
    {
        FakeProcess process = new(0);
        Task<int> run = Run(process);
        InstallationState confirmed = new("2.3.0", "2.2.0", null, new UpdateResult("2.3.0", UpdateTestDirectory.Since));
        _directory.State.Write(confirmed);
        await Task.Delay(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.Equal((0, false), (process.Stops, run.IsCompleted));

        _stopping.Cancel();

        Assert.Equal(0, await run.WaitAsync(Limit, TestContext.Current.CancellationToken));
        Assert.Equal((1, false), (process.Stops, process.IsKilled));
        Assert.Equal(confirmed, _directory.State.Read());
    }

    // The signal arrives between the check and the start of the version.
    [Fact]
    public async Task StopWhileTheVersionIsStartedIsNotLost()
    {
        FakeProcess process = new(0);

        int code = await Run(process, _stopping.Cancel).WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.Equal((0, 1, false), (code, process.Stops, process.IsKilled));
        Assert.Equal(Update, _directory.State.Read()?.Pending);
    }

    // Unlike a locked file this prevents the backup on every system.
    [Fact]
    public async Task ImpossibleBackupKeepsThePreviousVersion()
    {
        File.WriteAllText(_directory.Backups, "kein Ordner");

        Assert.Equal(UpdateStartup.RestartExitCode, await Run(new FakeProcess(0), () => Assert.Fail("The version was started.")).WaitAsync(Limit, TestContext.Current.CancellationToken));

        Assert.Equal(("2.2.0", null), (_directory.State.Read()?.Active, _directory.State.Read()?.Pending));
        Assert.Equal("vorher", _directory.ReadDatabase("spools.db"));
    }

    private Task<int> Run(FakeProcess process, Action? started = null)
        => new UpdateSupervisor(_directory.State, _directory.Backup, new FakeLauncher(process, started), _messages.Add, TimeSpan.FromSeconds(8)).Run([], _stopping.Token);

    private sealed class FakeLauncher(FakeProcess process, Action? started) : IVersionLauncher
    {
        public IVersionProcess Start(string version, IReadOnlyList<string> arguments)
        {
            started?.Invoke();
            return process;
        }
    }

    /// <summary>Ends only when it is asked to.</summary>
    private sealed class FakeProcess(int exitCode) : IVersionProcess
    {
        private readonly TaskCompletionSource<int> _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _stops;

        public int Stops => Volatile.Read(ref _stops);

        public bool IsKilled { get; private set; }

        public Task<int> Exit => _exit.Task;

        public void Stop()
        {
            Interlocked.Increment(ref _stops);
            _exit.TrySetResult(exitCode);
        }

        public void Kill()
        {
            IsKilled = true;
            _exit.TrySetResult(-1);
        }

        public void Dispose()
        {
        }
    }
}
