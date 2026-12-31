// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateSupervisorTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);
    private static readonly PendingUpdate Update = new("2.3.0", UpdateTestDirectory.Since);
    private static readonly string[] Arguments = ["--urls=http://0.0.0.0:5000", @"--DatabaseDirectory=C:\Mit Leerzeichen\"];

    private readonly UpdateTestDirectory _directory = new();
    private readonly List<string> _messages = [];

    public UpdateSupervisorTests()
    {
        _directory.WriteDatabase("spools.db", "vorher");
        _directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update));
    }

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void NewVersionHasTwoMinutes() => Assert.Equal(TimeSpan.FromMinutes(2), UpdateSupervisor.StartLimit);

    [Fact]
    public async Task ReadyVersionStaysActiveAndItsExitCodeIsPassedOn()
    {
        string? backupAtStart = null;
        FakeLauncher launcher = new(process =>
                                    {
                                        backupAtStart = UpdateTestDirectory.ReadContent(Path.Combine(_directory.Backup.GetDirectory(Update), "spools.db"));
                                        Confirm();
                                    });

        Task<int> run = Run(launcher, TimeSpan.FromSeconds(1));
        await Task.Delay(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        // The limit only applies until the version is ready.
        Assert.False(run.IsCompleted);
        Assert.False(launcher.Process.IsKilled);
        launcher.Process.End(UpdateStartup.RestartExitCode);
        Assert.Equal(UpdateStartup.RestartExitCode, await run.WaitAsync(Limit, TestContext.Current.CancellationToken));
        Assert.Equal("vorher", backupAtStart);
        Assert.Equal("2.3.0", launcher.Version);
        Assert.Equal(Arguments, launcher.Arguments);
        Assert.Equal("2.3.0", _directory.State.Read()?.Active);
    }

    [Fact]
    public async Task CrashAfterTheVersionWasReadyRestoresNothing()
    {
        FakeLauncher launcher = new(process =>
                                    {
                                        Confirm();
                                        _directory.WriteDatabase("spools.db", "neue Buchung");
                                        process.End(-1);
                                    });

        Assert.Equal(-1, await Run(launcher).WaitAsync(Limit, TestContext.Current.CancellationToken));

        Assert.Equal("neue Buchung", _directory.ReadDatabase("spools.db"));
        Assert.Equal("2.3.0", _directory.State.Read()?.Active);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(-532462766)]
    public async Task VersionThatEndsBeforeItIsReadyIsReplacedByThePreviousOne(int exitCode)
    {
        FakeLauncher launcher = new(process =>
                                    {
                                        _directory.WriteDatabase("spools.db", "umgebaut");
                                        process.End(exitCode);
                                    });

        await AssertReturnsToThePreviousVersion(launcher);
    }

    [Fact]
    public async Task VersionThatIsNotReadyInTimeIsEndedAndReplaced()
    {
        FakeLauncher launcher = new(_ => _directory.WriteDatabase("spools.db", "umgebaut"));

        await AssertReturnsToThePreviousVersion(launcher, TimeSpan.FromSeconds(1));

        Assert.True(launcher.Process.IsKilled);
    }

    [Fact]
    public async Task ProgramThatCannotBeStartedIsReplaced()
        => await AssertReturnsToThePreviousVersion(new FakeLauncher(_ => throw new System.ComponentModel.Win32Exception(2)));

    // Killing takes time; the version may become ready in the meantime and accept bookings.
    [Fact]
    public async Task VersionThatBecomesReadyWhileItIsEndedIsStartedAgain()
    {
        FakeLauncher launcher = new(process => process.Killed = () =>
                                                                {
                                                                    Confirm();
                                                                    _directory.WriteDatabase("spools.db", "neue Buchung");
                                                                });

        Assert.Equal(UpdateStartup.RestartExitCode, await Run(launcher, TimeSpan.FromSeconds(1)).WaitAsync(Limit, TestContext.Current.CancellationToken));

        Assert.Equal("2.3.0", _directory.State.Read()?.Active);
        Assert.Equal("neue Buchung", _directory.ReadDatabase("spools.db"));
    }

    [Fact]
    public async Task WithoutABackupTheNewVersionIsNotStarted()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "SQLite respects the lock of the test on Windows only");
        FakeLauncher launcher = new(_ => { });
        using (new FileStream(Path.Combine(_directory.Databases, "spools.db"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(UpdateStartup.RestartExitCode, await Run(launcher).WaitAsync(Limit, TestContext.Current.CancellationToken));
        }

        Assert.Null(launcher.Version);
        AssertFailed();
        Assert.Equal("vorher", _directory.ReadDatabase("spools.db"));
    }

    [Fact]
    public async Task InterruptedFirstStartKeepsItsBackup()
    {
        _directory.Backup.Create(Update);
        _directory.WriteDatabase("spools.db", "umgebaut", leaveWriteAheadLog: true);

        await AssertReturnsToThePreviousVersion(new FakeLauncher(process => process.End(1)));
    }

    [Fact]
    public async Task InterruptedWayBackIsContinuedWithoutAnotherStart()
    {
        _directory.Backup.Create(Update);
        _directory.WriteDatabase("spools.db", "umgebaut", leaveWriteAheadLog: true);
        _directory.State.Write(new InstallationState("2.2.0", "2.1.0", Update with { Failure = "zu langsam" }));
        FakeLauncher launcher = new(_ => { });

        Assert.Equal(UpdateStartup.RestartExitCode, await Run(launcher).WaitAsync(Limit, TestContext.Current.CancellationToken));

        Assert.Null(launcher.Version);
        AssertFailed();
        Assert.Equal("zu langsam", _directory.State.Read()?.LastUpdate?.Failure);
        Assert.Equal("vorher", _directory.ReadDatabase("spools.db"));
    }

    // Exit code 10 would let the start script try again without an end.
    [Fact]
    public async Task FailedWayBackStopsAndCanBeContinuedLater()
    {
        FakeLauncher launcher = new(process =>
                                    {
                                        _directory.WriteDatabase("spools.db", "umgebaut");
                                        process.End(1);
                                    });
        using (LockAfterBackup())
        {
            Assert.Equal(1, await Run(launcher).WaitAsync(Limit, TestContext.Current.CancellationToken));
        }

        Assert.NotNull(_directory.State.Read()?.Pending?.Failure);
        Assert.Contains(_messages, message => message.Contains(_directory.Backup.GetDirectory(Update), StringComparison.Ordinal));

        Assert.Equal(UpdateStartup.RestartExitCode, await Run(new FakeLauncher(_ => { })).WaitAsync(Limit, TestContext.Current.CancellationToken));
        Assert.Equal("vorher", _directory.ReadDatabase("spools.db"));

        // The backup exists already, so an unreadable copy in it lets only the way back fail.
        IDisposable LockAfterBackup()
        {
            _directory.Backup.Create(Update);
            return new FileStream(Path.Combine(_directory.Backup.GetDirectory(Update), "spools.db"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
    }

    [Fact]
    public async Task ClosingTheWindowIsNoFailure()
    {
        using CancellationTokenSource stopping = new();
        FakeLauncher launcher = new(process =>
                                    {
                                        _directory.WriteDatabase("spools.db", "umgebaut");
                                        process.End(0);
                                        stopping.CancelAfter(TimeSpan.FromMilliseconds(200));
                                    });

        await Run(launcher, stopping: stopping.Token).WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.Equal(new InstallationState("2.2.0", "2.1.0", Update), _directory.State.Read());
        Assert.Equal("umgebaut", _directory.ReadDatabase("spools.db"));
    }

    private async Task AssertReturnsToThePreviousVersion(FakeLauncher launcher, TimeSpan? startLimit = null)
    {
        int code = await Run(launcher, startLimit).WaitAsync(Limit, TestContext.Current.CancellationToken);

        Assert.Equal(UpdateStartup.RestartExitCode, code);
        AssertFailed();
        Assert.Equal("vorher", _directory.ReadDatabase("spools.db"));
        Assert.Contains(_messages, message => message.Contains(_directory.Backup.GetDirectory(Update), StringComparison.Ordinal));
    }

    private void AssertFailed()
    {
        InstallationState state = _directory.State.Read()!;
        Assert.Equal(("2.2.0", "2.1.0", null), (state.Active, state.Previous, state.Pending));
        Assert.Equal("2.3.0", state.LastUpdate?.Version);
        Assert.False(string.IsNullOrWhiteSpace(state.LastUpdate?.Failure));
    }

    private void Confirm() => _directory.State.Write(new InstallationState("2.3.0", "2.2.0", null, new UpdateResult("2.3.0", UpdateTestDirectory.Since)));

    private Task<int> Run(FakeLauncher launcher, TimeSpan? startLimit = null, CancellationToken stopping = default)
        => new UpdateSupervisor(_directory.State, _directory.Backup, launcher, _messages.Add, startLimit ?? TimeSpan.FromMinutes(1)).Run(Arguments, stopping);

    private sealed class FakeLauncher(Action<FakeProcess> started) : IVersionLauncher
    {
        public FakeProcess Process { get; } = new();

        public string? Version { get; private set; }

        public IReadOnlyList<string>? Arguments { get; private set; }

        public IVersionProcess Start(string version, IReadOnlyList<string> arguments)
        {
            Version = version;
            Arguments = arguments;
            started(Process);
            return Process;
        }
    }

    private sealed class FakeProcess : IVersionProcess
    {
        private readonly TaskCompletionSource<int> _exit = new();

        public Action? Killed { get; set; }

        public bool IsKilled { get; private set; }

        public Task<int> Exit => _exit.Task;

        public void End(int code) => _exit.TrySetResult(code);

        public void Stop()
        {
        }

        public void Kill()
        {
            IsKilled = true;
            Killed?.Invoke();
            End(-1);
        }

        public void Dispose()
        {
        }
    }
}
