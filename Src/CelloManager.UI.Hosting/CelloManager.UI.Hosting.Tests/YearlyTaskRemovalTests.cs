// ReSharper disable All

using EverTask.Abstractions;
using EverTask.Storage;
using EverTask.Storage.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Server = CelloManager.UI.Hosting.Tests.DatabaseCareServer;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The yearly task of version 3.1 and older, as EverTask has stored it, in the database of a new version.</summary>
public sealed class YearlyTaskRemovalTests : IAsyncDisposable
{
    private const string TaskKey = "Clean-Up-SpoolDatabase";

    private const string Assembly = "CelloManager.Core, Version=3.1.0.0, Culture=neutral, PublicKeyToken=null";

    private const string Schedule = """
                                    {"RunNow":false,"InitialDelay":null,"SpecificRunTime":null,"CronInterval":null,"SecondInterval":null,"MinuteInterval":null,"HourInterval":null,"DayInterval":null,"WeekInterval":null,"MonthInterval":{"Interval":12,"OnDay":3,"OnDays":[],"OnFirst":null,"OnTimes":["06:00:00"],"OnMonths":[]},"MaxRuns":null,"RunUntil":null,"Exclusions":{"Days":[0,6],"Dates":[],"Ranges":[],"Calendars":[]},"OccurrenceMode":1,"Misfire":{"Policy":1,"MaxAge":null,"MaxOccurrences":null,"OverflowPolicy":0,"MaxPendingOccurrences":1}}
                                    """;

    private readonly Server _server = new();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task NewInstallationOnlyPlansTheNightlyTask()
    {
        await _server.Run(_ => Task.CompletedTask);

        Assert.Equal(1, CountTasks());
        Assert.Equal(1, Server.Read(_server.Tasks, "SELECT COUNT(*) FROM QueuedTasks WHERE TaskKey = 'Clean-Up-Expired-Data'"));
    }

    [Theory]
    [InlineData(300)]
    [InlineData(-3)]
    public async Task StoredTaskIsRemovedWithoutARunAndWithoutAMessage(int daysUntilTheRun)
    {
        await CreateOldInstallation(DateTimeOffset.UtcNow.AddDays(daysUntilTheRun), false);

        await RunAndCheck();
        await RunAndCheck();
    }

    /// <summary>A server that was ended during the yearly run leaves the planned run beside the schedule.</summary>
    [Fact]
    public async Task InterruptedRunIsRemovedAsWell()
    {
        await CreateOldInstallation(DateTimeOffset.UtcNow.AddDays(300), true);

        await RunAndCheck();
    }

    private async Task RunAndCheck()
    {
        long runs = Server.Read(_server.Tasks, "SELECT COUNT(*) FROM TaskExecutionLogs") + Server.Read(_server.Tasks, "SELECT COUNT(*) FROM RunsAudit");

        // Long enough for EverTask to load its tasks.
        await _server.Run(_ => Task.Delay(500, TestContext.Current.CancellationToken));

        Assert.Empty(_server.Problems);
        Assert.Equal(0, Server.Read(_server.Tasks, "SELECT COUNT(*) FROM QueuedTasks WHERE Type LIKE '%CleanUpDatabaseTask,%'"));
        Assert.Equal(1, CountTasks());
        Assert.Equal(runs, Server.Read(_server.Tasks, "SELECT COUNT(*) FROM TaskExecutionLogs") + Server.Read(_server.Tasks, "SELECT COUNT(*) FROM RunsAudit"));
    }

    private long CountTasks() => Server.Read(_server.Tasks, "SELECT COUNT(*) FROM QueuedTasks");

    private async Task CreateOldInstallation(DateTimeOffset nextRun, bool isInterrupted)
        => await _server.Run(async services =>
                             {
                                 await using AsyncServiceScope scope = services.CreateAsyncScope();
                                 SqliteTaskStoreContext tasks = scope.ServiceProvider.GetRequiredService<SqliteTaskStoreContext>();
                                 await tasks.QueuedTasks.Where(task => task.TaskKey == TaskKey).ExecuteDeleteAsync(TestContext.Current.CancellationToken);
                                 QueuedTask schedule = CreateTask(nextRun);
                                 schedule.IsRecurring = true;
                                 schedule.NextRunUtc = nextRun;
                                 schedule.RecurringTask = Schedule;
                                 schedule.RecurringInfo = "every 12 month(s) on day 3 at 06:00 except Saturday - Sunday [durable occurrences, on misfire fire once]";
                                 schedule.TaskKey = TaskKey;
                                 tasks.QueuedTasks.Add(schedule);
                                 if(isInterrupted)
                                 {
                                     QueuedTask run = CreateTask(DateTimeOffset.UtcNow.AddMinutes(-5));
                                     run.ParentTaskId = schedule.Id;
                                     run.Status = QueuedTaskStatus.InProgress;
                                     tasks.QueuedTasks.Add(run);
                                 }

                                 await tasks.SaveChangesAsync(TestContext.Current.CancellationToken);
                             });

    private static QueuedTask CreateTask(DateTimeOffset time)
        => new()
           {
               Id = Guid.CreateVersion7(),
               CreatedAtUtc = DateTimeOffset.UtcNow.AddMonths(-3),
               Type = $"CelloManager.Core.Tasks.CleanUpDatabaseTask, {Assembly}",
               Handler = $"CelloManager.Core.Tasks.CleanUpDatabaseTaskhandler, {Assembly}",
               Request = "{}",
               QueueName = "recurring",
               Status = QueuedTaskStatus.WaitingQueue,
               ScheduledExecutionUtc = time,
           };
}
