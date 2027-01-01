// ReSharper disable All

using CelloManager.Core.Data;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Xunit;
using Fixture = CelloManager.Core.Tests.Databases.DatabaseCareFixture;

namespace CelloManager.Core.Tests.Databases;

/// <summary>Measuring and the button "Jetzt verkleinern".</summary>
public sealed class DatabaseCompactionTests
{
    private static readonly EntityId Run = EntityId.CreateNew();

    [Fact]
    public async Task NothingIsKnownBeforeTheFirstMeasurement()
    {
        using Fixture fixture = new();

        await fixture.WaitFor(_ => fixture.Received.Length > 0);

        Assert.Equal(new DatabaseCareStatus(), Assert.Single(fixture.Received));
    }

    [Fact]
    public async Task MeasurementAddsAllDatabasesAndReachesLateSubscribers()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 100, 20);
        Fixture.Create(fixture.Second, 50, 0);
        DatabaseUsage first = Fixture.Measure(fixture.First);
        DatabaseUsage second = Fixture.Measure(fixture.Second);
        Assert.InRange(first.Free, 20 * Fixture.PageSize, 25 * Fixture.PageSize);

        await fixture.Manager.Measure();

        DatabaseCareStatus expected = new(new DatabaseUsage(first.Size + second.Size, first.Free + second.Free));
        await fixture.WaitFor(status => status == expected);
        List<DatabaseCareStatus> late = [];
        using IDisposable subscription = fixture.Manager.Status.Subscribe(status => { lock (late) late.Add(status); });
        await fixture.WaitFor(_ => { lock (late) return late.Count > 0; });
        lock (late) Assert.Equal(expected, late[0]);
    }

    [Fact]
    public async Task UnreadableDatabaseGivesNoValuesUntilItIsReadable()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 10, 0);

        await fixture.Manager.Measure();

        DatabaseCareStatus status = await fixture.WaitFor(status => status.IsUnreadable);
        Assert.Null(status.Usage);
        Assert.False(File.Exists(fixture.Second));

        Fixture.Create(fixture.Second, 10, 0);
        await fixture.Manager.Measure();
        Assert.NotNull((await fixture.WaitFor(status => !status.IsUnreadable)).Usage);
    }

    // The pooled connection stays open like those of the server.
    [Fact]
    public async Task FilesOnTheDiskAreSmallerAtOnceAndKeepTheirData()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 100, 300);
        Fixture.Create(fixture.Second, 100, 5);
        using SqliteConnection open = new($"Data Source={fixture.First}");
        open.Open();
        using SqliteCommand command = open.CreateCommand();
        command.CommandText = "INSERT INTO Kept (Data) VALUES (zeroblob(10)); SELECT COUNT(*) FROM Kept;";
        Assert.Equal(2L, command.ExecuteScalar());
        long before = Fixture.Measure(fixture.First).Size + Fixture.Measure(fixture.Second).Size;

        Assert.Null(await fixture.Manager.Compact(Run));

        DatabaseCareStatus status = await fixture.WaitFor(status => status.LastCompaction is not null);
        long onDisk = new FileInfo(fixture.First).Length + new FileInfo(fixture.Second).Length;
        long gain = before - onDisk;
        Assert.InRange(gain, 305 * Fixture.PageSize, 320 * Fixture.PageSize);
        Assert.Equal((Run, gain), (status.LastCompaction!.RunId, status.LastCompaction.Gain));
        Assert.Empty(status.LastCompaction.Failures);
        Assert.Equal((new DatabaseUsage(onDisk, 0), false), (status.Usage, status.IsCompacting));
        Assert.Equal(0, new FileInfo(fixture.First + "-wal") is { Exists: true } log ? log.Length : 0);
        Assert.Equal((2, 1), (Fixture.Read(fixture.First, "SELECT COUNT(*) FROM Kept"), Fixture.Read(fixture.Second, "SELECT COUNT(*) FROM Kept")));
        Assert.Contains(fixture.Received, received => received.IsCompacting);
        string[] entries = fixture.Logger.Get(LogLevel.Information);
        Assert.Contains(entries, entry => entry.Contains("first.db", StringComparison.Ordinal) && entry.Any(char.IsDigit));
        Assert.Contains(entries, entry => entry.Contains("second.db", StringComparison.Ordinal) && entry.Any(char.IsDigit));
    }

    [Fact]
    public async Task WithoutEmptySpaceTheGainIsZero()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 10, 0);
        Fixture.Create(fixture.Second, 10, 0);

        Assert.Null(await fixture.Manager.Compact(Run));

        CompactionResult result = (await fixture.WaitFor(status => status.LastCompaction is not null)).LastCompaction!;
        Assert.Equal(0, result.Gain);
        Assert.Empty(result.Failures);
    }

    // The first file needs more space than the second one.
    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public async Task TwiceTheSizeMustBeFree(int difference, bool isEnough)
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 300, 50);
        Fixture.Create(fixture.Second, 20, 50);
        DatabaseUsage first = Fixture.Measure(fixture.First);
        DatabaseUsage second = Fixture.Measure(fixture.Second);
        long available = first.Size * 2 + difference;
        string? asked = null;
        fixture.Space = directory =>
                        {
                            asked = directory;
                            return new FolderSpace("C", available);
                        };

        Assert.Null(await fixture.Manager.Compact(Run));

        CompactionResult result = (await fixture.WaitFor(status => status.LastCompaction is not null)).LastCompaction!;
        Assert.Equal(Path.GetDirectoryName(fixture.First), asked);
        Assert.Equal(0, Fixture.Measure(fixture.Second).Free);
        if(isEnough)
        {
            Assert.Empty(result.Failures);
            Assert.Equal(0, Fixture.Measure(fixture.First).Free);
            return;
        }

        CompactionFailure failure = Assert.Single(result.Failures);
        Assert.Equal("first.db", failure.Database);
        Assert.Contains(DataSize.Format(first.Size * 2), failure.Reason, StringComparison.Ordinal);
        Assert.Contains(DataSize.Format(available), failure.Reason, StringComparison.Ordinal);
        Assert.Equal(first, Fixture.Measure(fixture.First));
        Assert.Equal(second.Size - Fixture.Measure(fixture.Second).Size, result.Gain);
    }

    [Fact]
    public async Task UnknownFreeSpaceIsEnough()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 20, 50);
        Fixture.Create(fixture.Second, 20, 50);
        fixture.Space = _ => throw new IOException("Das Laufwerk ist nicht bereit.");

        Assert.Null(await fixture.Manager.Compact(Run));

        Assert.Empty((await fixture.WaitFor(status => status.LastCompaction is not null)).LastCompaction!.Failures);
        Assert.Equal((0, 0), (Fixture.Measure(fixture.First).Free, Fixture.Measure(fixture.Second).Free));
    }

    [Fact]
    public async Task BrokenDatabaseIsNamedAndDoesNotStopTheOthers()
    {
        using Fixture fixture = new();
        File.WriteAllText(fixture.First, new string('x', 10_000));
        Fixture.Create(fixture.Second, 20, 50);

        Assert.Null(await fixture.Manager.Compact(Run));

        DatabaseCareStatus status = await fixture.WaitFor(status => status.LastCompaction is not null);
        CompactionFailure failure = Assert.Single(status.LastCompaction!.Failures);
        Assert.Equal("first.db", failure.Database);
        Assert.NotEmpty(failure.Reason);
        Assert.InRange(status.LastCompaction.Gain, 50 * Fixture.PageSize, 60 * Fixture.PageSize);
        Assert.Equal((null, true, false), (status.Usage, status.IsUnreadable, status.IsCompacting));
        Assert.Equal(0, Fixture.Measure(fixture.Second).Free);
        Assert.Contains("first.db", Assert.Single(fixture.Logger.Get(LogLevel.Error)), StringComparison.Ordinal);

        EntityId repeated = EntityId.CreateNew();
        Assert.Null(await fixture.Manager.Compact(repeated));
        await fixture.WaitFor(status => status.LastCompaction?.RunId == repeated);
    }

    [Theory]
    [InlineData(BackgroundWorkKind.ExpiredData, "abgelaufene Daten")]
    [InlineData(BackgroundWorkKind.Update, "Update")]
    [InlineData(BackgroundWorkKind.Restart, "startet gerade neu")]
    [InlineData(BackgroundWorkKind.DatabaseCare, "läuft bereits")]
    public async Task OtherBackgroundWorkIsNamedAsTheReason(BackgroundWorkKind kind, string expected)
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 20, 50);
        Fixture.Create(fixture.Second, 20, 50);

        using (fixture.Work.Begin(kind))
        {
            ErrorMessage? error = await fixture.Manager.Compact(Run);
            Assert.Contains(expected, error?.Message, StringComparison.Ordinal);
        }

        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(fixture.Received, status => status.IsCompacting || status.LastCompaction is not null);
        Assert.NotEqual(0, Fixture.Measure(fixture.First).Free);

        Assert.Null(await fixture.Manager.Compact(Run));
        await fixture.WaitFor(status => status.LastCompaction is not null);
    }

    [Fact]
    public async Task OnlyOneOfTwoBrowsersStartsTheCompaction()
    {
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using Fixture fixture = new(async action =>
                                    {
                                        await release.Task;
                                        await action();
                                    });
        Fixture.Create(fixture.First, 20, 50);
        Fixture.Create(fixture.Second, 20, 50);
        EntityId[] runs = [.. Enumerable.Range(0, 8).Select(_ => EntityId.CreateNew())];

        ErrorMessage?[] answers = await Task.WhenAll(runs.Select(run => Task.Run(() => fixture.Manager.Compact(run)))).WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        EntityId started = runs[Assert.Single(Enumerable.Range(0, runs.Length), index => answers[index] is null)];
        Assert.All(answers.OfType<ErrorMessage>(), error => Assert.Contains("läuft bereits", error.Message, StringComparison.Ordinal));
        await fixture.WaitFor(status => status.IsCompacting);

        // Opening the options meanwhile must neither wait nor end the display.
        await fixture.Manager.Measure().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);
        Assert.True(fixture.Current.IsCompacting);

        release.SetResult();
        Assert.Equal(started, (await fixture.WaitFor(status => status is { IsCompacting: false, LastCompaction: not null })).LastCompaction!.RunId);
        Assert.Null(await fixture.Manager.Compact(Run));
        await fixture.WaitFor(status => status.LastCompaction?.RunId == Run);
    }
}
