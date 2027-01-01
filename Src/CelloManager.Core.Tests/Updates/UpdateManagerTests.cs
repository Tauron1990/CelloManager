// ReSharper disable All

using System.Threading.Channels;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class UpdateManagerTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly FakeReleaseSource _source = new();
    private readonly FakeInstaller _installer = new();
    private readonly CountingRestart _restart = new();
    private readonly BackgroundWork _work = new();
    private readonly ManualTime _time = new();
    private readonly List<UpdateStatus> _received = [];
    private IDisposable? _subscription;

    public void Dispose() => _subscription?.Dispose();

    [Fact]
    public async Task EverySubscriberStartsWithTheCurrentState()
    {
        UpdateResult result = new("2.9.0", UpdateTestDirectory.Since, "Grund");
        _installer.LastUpdate = result;
        UpdateManager manager = Create();
        await WaitFor(status => status == new UpdateStatus("2.9.0", LastUpdate: result));

        _source.Latest = FakeReleaseSource.Release("2.10.0");
        await manager.Check();
        await WaitFor(status => status.Available?.Version == "2.10.0");

        List<UpdateStatus> late = [];
        using IDisposable second = manager.Status.Subscribe(status => { lock (late) late.Add(status); });
        await WaitUntil(() => { lock (late) return late.Count > 0; });
        lock (late) Assert.Equal("2.10.0", late[0].Available?.Version);
    }

    [Theory]
    [InlineData("2.9.0", "2.10.0", true)]
    [InlineData("2.10.0", "2.9.0", false)]
    [InlineData("2.10.0", "2.10.0", false)]
    [InlineData("2.10.9", "3.0.0", true)]
    public async Task OnlyAHigherNumberIsOffered(string installed, string latest, bool isOffered)
    {
        UpdateManager manager = Create(installed);
        _source.Latest = FakeReleaseSource.Release(latest);

        await manager.Check();

        await WaitFor(status => status.LastCheck == _time.Now);
        Assert.Equal(isOffered ? latest : null, Current.Available?.Version);
        Assert.Null(Current.CheckError);
    }

    [Fact]
    public async Task ReleaseIsPassedOnWithItsDescription()
    {
        UpdateManager manager = Create();
        _source.Latest = FakeReleaseSource.Release("2.10.0");

        await manager.Check();

        await WaitFor(status => status.Available is not null);
        Assert.Equal(
            new UpdateRelease("2.10.0", "Neues in 2.10.0", UpdateTestDirectory.Since, "https://github.com/Tauron1990/CelloManager/releases/tag/v2.10.0"),
            Current.Available);
    }

    [Fact]
    public async Task AtMostOneRequestPerMinuteIsSent()
    {
        UpdateManager manager = Create();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(manager.Check)));
        Assert.Equal(1, _source.Requests);

        _time.Now += TimeSpan.FromSeconds(59);
        await manager.Check();
        Assert.Equal(1, _source.Requests);

        _time.Now += TimeSpan.FromSeconds(1);
        await manager.Check();
        Assert.Equal(2, _source.Requests);
    }

    [Fact]
    public async Task FailedCheckKeepsTheLastResult()
    {
        UpdateManager manager = Create();
        _source.Latest = FakeReleaseSource.Release("2.10.0");
        await manager.Check();

        _source.RequestError = new HttpRequestException("offline");
        _time.Now += TimeSpan.FromMinutes(5);
        await manager.Check();

        await WaitFor(status => status.CheckError is not null);
        Assert.Equal("2.10.0", Current.Available?.Version);
        Assert.Equal(_time.Now, Current.LastCheck);

        // Failed requests count for the limit, too.
        await manager.Check();
        Assert.Equal(2, _source.Requests);

        _source.RequestError = null;
        _time.Now += TimeSpan.FromMinutes(5);
        await manager.Check();
        await WaitFor(status => status.CheckError is null && status.LastCheck == _time.Now);
    }

    [Fact]
    public async Task InstallationReportsItsStepsAndRestartsTheServer()
    {
        UpdateManager manager = await CreateWithRelease();

        Assert.Null(await manager.Install());
        await _installer.Started.Task.WaitAsync(Limit, TestContext.Current.CancellationToken);
        Assert.Equal(_source.Latest, _installer.Release);
        _installer.Progress!(UpdateStep.Downloading, 42);
        await WaitFor(status => status is { Step: UpdateStep.Downloading, Progress: 42 });
        _installer.Progress(UpdateStep.Verifying, 0);
        await WaitFor(status => status.Step == UpdateStep.Verifying);
        Assert.Equal(0, _restart.Count);

        _installer.Finish.SetResult();

        await WaitFor(status => status.Step == UpdateStep.Restarting);
        await WaitUntil(() => _restart.Count == 1);
    }

    [Fact]
    public async Task SecondInstallationJoinsTheRunningOne()
    {
        UpdateManager manager = await CreateWithRelease();

        ErrorMessage?[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(manager.Install)));
        Assert.All(results, Assert.Null);
        _installer.Finish.SetResult();
        await WaitUntil(() => _restart.Count == 1);

        // Until the server has ended, a further request must not start again.
        Assert.Null(await manager.Install());
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Equal((1, 1), (_installer.Count, _restart.Count));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailedInstallationIsReportedAndCanBeRepeated(bool isExpected)
    {
        UpdateManager manager = await CreateWithRelease();
        await manager.Install();
        _installer.Finish.SetException(isExpected ? new UpdateException("Die Prüfsumme ist falsch.") : new InvalidOperationException("C:\\geheim"));

        await WaitFor(status => status is { Step: UpdateStep.None, InstallError: not null });
        Assert.Equal(isExpected, Current.InstallError == "Die Prüfsumme ist falsch.");
        Assert.DoesNotContain("geheim", Current.InstallError, StringComparison.Ordinal);
        Assert.Equal("2.10.0", Current.Available?.Version);
        Assert.Equal(0, _restart.Count);

        _installer.Reset();
        Assert.Null(await manager.Install());
        await WaitFor(status => status is { Step: not UpdateStep.None, InstallError: null });
        await WaitUntil(() => _installer.Count == 2);
    }

    /// <summary>The databases must not be compacted from the click until the restart or the failure.</summary>
    [Fact]
    public async Task InstallationIsBackgroundWorkUntilItFails()
    {
        UpdateManager manager = await CreateWithRelease();
        AssertIdle();

        await manager.Install();
        Assert.False(_work.TryBeginAlone(BackgroundWorkKind.DatabaseCare, out IDisposable? rejected, out BackgroundWorkKind obstacle));
        Assert.Equal((null, BackgroundWorkKind.Update), (rejected, obstacle));
        _installer.Finish.SetException(new UpdateException("Die Prüfsumme ist falsch."));
        await WaitFor(status => status is { Step: UpdateStep.None, InstallError: not null });
        AssertIdle();

        _installer.Reset();
        await manager.Install();
        _installer.Finish.SetResult();
        await WaitUntil(() => _restart.Count == 1);
        Assert.False(_work.TryBeginAlone(BackgroundWorkKind.DatabaseCare, out _, out _));

        void AssertIdle()
        {
            Assert.True(_work.TryBeginAlone(BackgroundWorkKind.DatabaseCare, out IDisposable? work, out _));
            work!.Dispose();
        }
    }

    [Fact]
    public async Task WithoutANewReleaseNothingIsInstalled()
    {
        UpdateManager manager = Create();
        Assert.False(string.IsNullOrWhiteSpace((await manager.Install())?.Message));

        _source.Latest = FakeReleaseSource.Release("2.9.0");
        await manager.Check();

        Assert.NotNull(await manager.Install());
        Assert.Equal(0, _installer.Count);
    }

    [Theory]
    [InlineData(null, 1, UpdateObstacle.NotStartedByScript)]
    [InlineData(0, 1, UpdateObstacle.NotStartedByScript)]
    [InlineData(1, 2, UpdateObstacle.StartScriptOutdated)]
    [InlineData(2, 2, UpdateObstacle.None)]
    [InlineData(3, 2, UpdateObstacle.None)]
    [InlineData(1, 0, UpdateObstacle.None)]
    public async Task ObstacleIsNamedAndPreventsTheInstallation(int? startScript, int needed, UpdateObstacle expected)
    {
        UpdateManager manager = Create(installation: startScript is { } number ? new Installation(@"C:\Cello", "2.9.0", number) : null);
        _source.Latest = FakeReleaseSource.Release("2.10.0", needed);

        await manager.Check();

        await WaitFor(status => status.Available is not null);
        Assert.Equal(expected, Current.Obstacle);
        Assert.Equal(expected == UpdateObstacle.None, await manager.Install() is null);
        if(expected != UpdateObstacle.None) Assert.Equal(0, _installer.Count);
    }

    // A check during the installation must neither change its display nor its release.
    [Fact]
    public async Task CheckDuringAnInstallationKeepsTheStep()
    {
        UpdateManager manager = await CreateWithRelease();
        await manager.Install();
        await _installer.Started.Task.WaitAsync(Limit, TestContext.Current.CancellationToken);
        _installer.Progress!(UpdateStep.Downloading, 30);
        await WaitFor(status => status.Progress == 30);

        _source.Latest = FakeReleaseSource.Release("2.11.0");
        _time.Now += TimeSpan.FromHours(1);
        await manager.Check();
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.Equal((UpdateStep.Downloading, 30), (Current.Step, Current.Progress));
        Assert.Equal("2.10.0", _installer.Release?.Version.ToString());
    }

    [Fact]
    public async Task DisabledUpdatesAskNobodyAndNameTheReason()
    {
        UpdateResult result = new("2.9.0", UpdateTestDirectory.Since);
        _installer.LastUpdate = result;
        _source.Latest = FakeReleaseSource.Release("2.10.0");
        UpdateManager manager = Create("2.9.0", new Installation(@"C:\Cello", "2.9.0", 1), false);

        await manager.Check();
        ErrorMessage? error = await manager.Install();

        await WaitFor(status => status == new UpdateStatus("2.9.0", InstallError: "Die Aktualisierung ist auf diesem Server abgeschaltet.", LastUpdate: result));
        Assert.Equal(Current.InstallError, error?.Message);
        Assert.Equal((0, 0, 0), (_source.Requests, _installer.Count, _restart.Count));
    }

    [Fact]
    public async Task ServiceChecksShortlyAfterTheStartAndThenDaily()
    {
        CountingManager manager = new();
        ManualTime time = new();
        using UpdateCheckService service = new(manager, time);

        await service.StartAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
        TimeSpan first = await time.NextTimer();
        Assert.Equal(0, manager.Checks);
        Assert.InRange(first, TimeSpan.FromTicks(1), TimeSpan.FromMinutes(1));

        time.Fire();
        Assert.Equal(TimeSpan.FromHours(24), await time.NextTimer());
        Assert.Equal(1, manager.Checks);

        // A failed check must not end the service.
        time.Fire();
        Assert.Equal(TimeSpan.FromHours(24), await time.NextTimer());
        Assert.Equal(2, manager.Checks);
        await service.StopAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
    }

    private UpdateStatus Current
    {
        get
        {
            lock (_received) return _received[^1];
        }
    }

    private async Task<UpdateManager> CreateWithRelease()
    {
        UpdateManager manager = Create();
        _source.Latest = FakeReleaseSource.Release("2.10.0");
        await manager.Check();
        await WaitFor(status => status.Available is not null);
        return manager;
    }

    private UpdateManager Create(string installed = "2.9.0") => Create(installed, new Installation(@"C:\Cello", installed, 1));

    private UpdateManager Create(Installation? installation) => Create("2.9.0", installation);

    private UpdateManager Create(string installed, Installation? installation, bool isEnabled = true)
    {
        UpdateManager manager = new(Version.Parse(installed), installation, ServerPlatform.Windows, _source, _installer, _restart, _work, _time, NullLogger<UpdateManager>.Instance, isEnabled);
        _subscription = manager.Status.Subscribe(status => { lock (_received) _received.Add(status); });
        return manager;
    }

    private Task WaitFor(Predicate<UpdateStatus> condition)
        => WaitUntil(() =>
                     {
                         lock (_received) return _received.Count > 0 && condition(_received[^1]);
                     });

    private static async Task WaitUntil(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private sealed class FakeInstaller : IUpdateInstaller
    {
        private int _count;

        public UpdateResult? LastUpdate { get; set; }

        public ReleaseInfo? Release { get; private set; }

        public Action<UpdateStep, int>? Progress { get; private set; }

        public int Count => Volatile.Read(ref _count);

        public TaskCompletionSource Started { get; private set; } = new();

        public TaskCompletionSource Finish { get; private set; } = new();

        public void Reset() => Finish = new TaskCompletionSource();

        public Task Prepare(ReleaseInfo release, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _count);
            Release = release;
            Progress = progress;
            progress(UpdateStep.Downloading, 0);
            Started.TrySetResult();
            return Finish.Task;
        }
    }

    private sealed class CountingRestart : IServerRestart
    {
        private int _count;

        public int Count => Volatile.Read(ref _count);

        public void Restart() => Interlocked.Increment(ref _count);
    }

    private sealed class CountingManager : IUpdateManager
    {
        private int _checks;

        public int Checks => Volatile.Read(ref _checks);

        public IObservable<UpdateStatus> Status => throw new NotSupportedException();

        public Task Check()
        {
            Interlocked.Increment(ref _checks);
            throw new HttpRequestException("offline");
        }

        public Task<ErrorMessage?> Install() => throw new NotSupportedException();
    }

    /// <summary>A clock that only moves by hand, with one timer that only fires by hand.</summary>
    private sealed class ManualTime : TimeProvider
    {
        private readonly Channel<ManualTimer> _timers = Channel.CreateUnbounded<ManualTimer>();
        private ManualTimer? _current;

        public DateTimeOffset Now { get; set; } = UpdateTestDirectory.Since;

        public override DateTimeOffset GetUtcNow() => Now;

        public async Task<TimeSpan> NextTimer()
        {
            _current = await _timers.Reader.ReadAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(Limit, TestContext.Current.CancellationToken);
            return _current.DueTime;
        }

        public void Fire() => _current!.Callback(_current.State);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            ManualTimer timer = new(callback, state, dueTime);
            if(dueTime != Timeout.InfiniteTimeSpan) _timers.Writer.TryWrite(timer);
            return timer;
        }
    }

    private sealed record ManualTimer(TimerCallback Callback, object? State, TimeSpan DueTime) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
