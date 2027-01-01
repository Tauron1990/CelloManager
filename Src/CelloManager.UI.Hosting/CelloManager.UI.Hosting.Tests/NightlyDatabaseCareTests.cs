// ReSharper disable All

using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Server = CelloManager.UI.Hosting.Tests.DatabaseCareServer;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The nightly run with the real scheduler.</summary>
public sealed class NightlyDatabaseCareTests : IAsyncDisposable
{
    private const string TaskKey = "Clean-Up-Expired-Data";

    private readonly Server _server = new();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    // A database that is added later fails here until it is included.
    [Fact]
    public async Task EveryDatabaseFileOfTheServerIsIncluded()
        => await _server.Run(services =>
                             {
                                 IEnumerable<string> files = Directory.GetFiles(_server.DatabaseDirectory, "*.db").Select(path => Path.GetFileName(path));
                                 Assert.Equal(files.Order(StringComparer.Ordinal), services.GetServices<ServerDatabase>().Select(database => database.Name).Order(StringComparer.Ordinal));
                                 return Task.CompletedTask;
                             });

    // Older versions have planned the task without a time zone, which means UTC.
    [Fact]
    public async Task TaskRunsAtThreeInTheTimeOfTheServer()
    {
        await _server.Run(_ => Task.CompletedTask);
        Server.Execute(_server.Tasks, $"UPDATE QueuedTasks SET RecurringTask = json_remove(RecurringTask, '$.TimeZoneId') WHERE TaskKey = '{TaskKey}'");
        Assert.Equal(0, Server.Read(_server.Tasks, "SELECT COUNT(*) FROM QueuedTasks WHERE RecurringTask LIKE '%TimeZone%'"));

        // After a missed run EverTask may plan one more run with the old schedule.
        MissRun();
        await _server.Run(Server.WaitForNightlyRun);
        MissRun();
        await _server.Run(Server.WaitForNightlyRun);

        Assert.Equal(new TimeOnly(3, 0), TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(NextRun(), TimeZoneInfo.Local).DateTime));
    }

    [Fact]
    public async Task MissedRunDeletesExpiredDataAndThenCompactsAllDatabases()
    {
        await CreateExpiredFeedback();
        Server.AddEmptySpace(_server.Spools, 3_000_000);
        Server.AddEmptySpace(_server.Tasks, 3_000_000);
        MissRun();

        await _server.Run(async services =>
                          {
                              FeedbackRepository repository = services.GetRequiredService<FeedbackRepository>();
                              await Server.WaitFor(() => repository.GetAll().Count == 0);
                              await Server.WaitForNightlyRun(services);

                              // On the disk, while the server is running.
                              Assert.InRange(new FileInfo(_server.Spools).Length, 1, 1_000_000);
                              Assert.InRange(new FileInfo(_server.Tasks).Length, 1, 1_000_000);
                          });

        Assert.Empty(_server.OwnProblems);
        Assert.True(Server.HasStatistics(_server.Spools));
    }

    [Fact]
    public async Task FailedDeletionDoesNotPreventTheCare()
    {
        await CreateExpiredFeedback();
        Server.Execute(_server.Spools, "CREATE TRIGGER Blocked BEFORE DELETE ON Feedback BEGIN SELECT RAISE(ABORT, 'blocked'); END;");
        Server.AddEmptySpace(_server.Spools, 3_000_000);
        MissRun();

        await _server.Run(async services =>
                          {
                              await Server.WaitForNightlyRun(services);
                              Assert.InRange(Server.ReadEmptyPages(_server.Spools), 0, 5);
                              Assert.Single(services.GetRequiredService<FeedbackRepository>().GetAll());
                          });

        Assert.NotEmpty(_server.OwnProblems);
    }

    // Both the queue of spools.db and the scheduler with tasks.db keep working.
    [Fact]
    public async Task ChangesDuringTheCompactionWaitAndAreKept()
    {
        await _server.Run(_ => Task.CompletedTask);
        Server.Execute(_server.Spools, "CREATE TABLE Large (Data BLOB); INSERT INTO Large VALUES (randomblob(30000000));");
        Server.AddEmptySpace(_server.Spools, 10_000_000);
        const int count = 50;

        await _server.Run(async services =>
                          {
                              FeedbackRepository repository = services.GetRequiredService<FeedbackRepository>();
                              IDatabaseCareManager care = services.GetRequiredService<IDatabaseCareManager>();
                              DatabaseCareStatus latest = new();
                              using IDisposable subscription = care.Status.Subscribe(status => Volatile.Write(ref latest, status));
                              Assert.Null(await care.Compact(EntityId.CreateNew()));

                              bool[] added = await Task.WhenAll(Enumerable.Range(0, count).Select(number => Task.Run(() => repository.Add(CreateFeedback($"Nummer {number}", null)))))
                                                       .WaitAsync(Server.Limit, TestContext.Current.CancellationToken);

                              Assert.DoesNotContain(false, added);
                              await Server.WaitFor(() => Volatile.Read(ref latest) is { IsCompacting: false, LastCompaction: not null });
                              Assert.Empty(latest.LastCompaction!.Failures);
                              Assert.InRange(latest.LastCompaction.Gain, 9_000_000, 11_000_000);
                          });

        Assert.Equal(count, Server.Read(_server.Spools, "SELECT COUNT(*) FROM Feedback"));
        Assert.Empty(_server.OwnProblems);
    }

    private static FeedbackEntry CreateFeedback(string text, DateTimeOffset? closed)
        => new(
            EntityId.CreateNew(),
            FeedbackKind.Problem,
            text,
            null,
            DateTimeOffset.UtcNow,
            new FeedbackContext("3.2.0", "Dashboard", "/", "Edge", []),
            closed is null ? FeedbackState.New : FeedbackState.Done,
            null,
            closed);

    private Task CreateExpiredFeedback()
        => _server.Run(async services => await services.GetRequiredService<FeedbackRepository>().Add(CreateFeedback("Abgelaufen", DateTimeOffset.UtcNow.AddMonths(-25))));

    private DateTimeOffset NextRun()
        => DateTimeOffset.FromUnixTimeSeconds(Server.Read(_server.Tasks, $"SELECT unixepoch(NextRunUtc) FROM QueuedTasks WHERE TaskKey = '{TaskKey}'"));

    /// <summary>Simulates a server that was switched off at the planned time.</summary>
    private void MissRun()
    {
        // EverTask never runs the same time twice, so the run of an earlier call must be forgotten.
        Server.Execute(_server.Tasks, "DELETE FROM QueuedTasks WHERE ParentTaskId IS NOT NULL");
        Assert.Equal(1, Server.Execute(_server.Tasks, $"UPDATE QueuedTasks SET NextRunUtc = datetime('now', '-3 days') || '+00:00', ScheduledExecutionUtc = datetime('now', '-3 days') || '+00:00' WHERE TaskKey = '{TaskKey}'"));
    }
}
