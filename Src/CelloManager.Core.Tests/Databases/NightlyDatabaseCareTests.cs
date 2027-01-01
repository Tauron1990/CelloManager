// ReSharper disable All

using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using Microsoft.Extensions.Logging;
using Xunit;
using Fixture = CelloManager.Core.Tests.Databases.DatabaseCareFixture;

namespace CelloManager.Core.Tests.Databases;

public sealed class NightlyDatabaseCareTests
{
    [Fact]
    public async Task ExactlyAQuarterIsNotEnough()
    {
        using Fixture fixture = new();
        Fixture.CreateWithEmptyQuarter(fixture.First);
        Fixture.CreateWithEmptyQuarter(fixture.Second);
        DatabaseUsage before = Fixture.Measure(fixture.First);

        // One more empty page makes the difference.
        Fixture.Execute(fixture.Second, "CREATE TABLE Gone (Id INTEGER); DROP TABLE Gone;");
        long size = Fixture.Measure(fixture.Second).Size;
        for (int count = 1; Fixture.Measure(fixture.Second) is { } usage && usage.Free * 4 <= usage.Size; count++)
        {
            Fixture.Execute(fixture.Second, $"CREATE TABLE Gone (Data BLOB); INSERT INTO Gone VALUES (zeroblob({(size / 4) + (count * Fixture.PageSize)})); DROP TABLE Gone;");
        }

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        // The statistics may take some of the empty pages.
        Assert.Equal(before.Size, Fixture.Measure(fixture.First).Size);
        Assert.NotEqual(0, Fixture.Measure(fixture.First).Free);
        Assert.Equal(0, Fixture.Measure(fixture.Second).Free);
        Assert.Contains("second.db", Assert.Single(fixture.Logger.Get(LogLevel.Information)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StatisticsOfAllDatabasesAreUpdatedAndTheNewValuesPublished()
    {
        using Fixture fixture = new();
        CreateWithIndex(fixture.First);
        CreateWithIndex(fixture.Second);
        Assert.False(Fixture.HasStatistics(fixture.First));

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        Assert.True(Fixture.HasStatistics(fixture.First));
        Assert.True(Fixture.HasStatistics(fixture.Second));
        long size = Fixture.Measure(fixture.First).Size + Fixture.Measure(fixture.Second).Size;
        DatabaseCareStatus status = await fixture.WaitFor(status => status.Usage?.Size == size);
        Assert.Equal((false, null), (status.IsCompacting, status.LastCompaction));
        Assert.DoesNotContain(fixture.Received, received => received.IsCompacting);
    }

    [Theory]
    [InlineData(BackgroundWorkKind.Update)]
    [InlineData(BackgroundWorkKind.DatabaseCare)]
    [InlineData(BackgroundWorkKind.ExpiredData)]
    public async Task OtherBackgroundWorkPostponesOnlyTheCompaction(BackgroundWorkKind kind)
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 20, 200);
        CreateWithIndex(fixture.Second);

        using (fixture.Work.Begin(kind)) await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        Assert.NotEqual(0, Fixture.Measure(fixture.First).Free);
        Assert.True(Fixture.HasStatistics(fixture.Second));
        Assert.Empty(fixture.Logger.Get(LogLevel.Warning));
        Assert.Empty(fixture.Logger.Get(LogLevel.Error));

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);
        Assert.Equal(0, Fixture.Measure(fixture.First).Free);
    }

    [Fact]
    public async Task MissingSpaceIsAWarningAndChangesNothing()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 20, 200);
        Fixture.Create(fixture.Second, 20, 50);
        long second = Fixture.Measure(fixture.Second).Size;
        fixture.Space = _ => new FolderSpace("C", second * 2);

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        Assert.Contains("first.db", Assert.Single(fixture.Logger.Get(LogLevel.Warning)), StringComparison.Ordinal);
        Assert.NotEqual(0, Fixture.Measure(fixture.First).Free);
        Assert.Equal(0, Fixture.Measure(fixture.Second).Free);
    }

    // Without need for more space nobody has to be warned.
    [Fact]
    public async Task MissingSpaceWithoutEmptySpaceIsNoWarning()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 20, 0);
        Fixture.Create(fixture.Second, 20, 0);
        fixture.Space = _ => new FolderSpace("C", 0);

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        Assert.Empty(fixture.Logger.Get(LogLevel.Warning));
    }

    [Fact]
    public async Task BrokenDatabaseIsReportedAndDoesNotStopTheOthers()
    {
        using Fixture fixture = new();
        File.WriteAllText(fixture.First, new string('x', 10_000));
        Fixture.Create(fixture.Second, 20, 200);

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        Assert.Equal(0, Fixture.Measure(fixture.Second).Free);
        string[] errors = fixture.Logger.Get(LogLevel.Error);
        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Contains("first.db", error, StringComparison.Ordinal));
        Assert.True((await fixture.WaitFor(status => status.IsUnreadable)).Usage is null);
    }

    [Fact]
    public async Task ResultOfAUserStaysKnownAfterTheNight()
    {
        using Fixture fixture = new();
        Fixture.Create(fixture.First, 20, 50);
        Fixture.Create(fixture.Second, 20, 50);
        EntityId run = EntityId.CreateNew();
        await fixture.Manager.Compact(run);
        await fixture.WaitFor(status => status is { IsCompacting: false, LastCompaction: not null });
        Fixture.Execute(fixture.First, "CREATE TABLE Gone (Data BLOB); INSERT INTO Gone VALUES (zeroblob(900000)); DROP TABLE Gone;");

        await fixture.Manager.RunNightly().WaitAsync(Fixture.Limit, TestContext.Current.CancellationToken);

        Assert.Equal(0, Fixture.Measure(fixture.First).Free);
        DatabaseCareStatus status = await fixture.WaitFor(status => status is { IsCompacting: false, Usage.Free: 0 });
        Assert.Equal(run, status.LastCompaction?.RunId);
    }

    private static void CreateWithIndex(string path)
    {
        Fixture.Create(path, 10, 0);
        Fixture.Execute(path, "CREATE TABLE Names (Id INTEGER PRIMARY KEY, Name TEXT); CREATE INDEX IX_Names ON Names (Name);"
                            + "WITH RECURSIVE numbers(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM numbers WHERE n < 500) INSERT INTO Names (Name) SELECT 'Name ' || (n % 20) FROM numbers;");
    }
}
