// ReSharper disable All

using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Server = CelloManager.UI.Hosting.Tests.DatabaseCareServer;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The daily run with the real scheduler: feedback, jobs and the care of the databases do not depend on each other.</summary>
public sealed class NightlyJobCleanUpTests : IAsyncDisposable
{
    private const string TaskKey = "Clean-Up-Expired-Data";

    private readonly Server _server = new();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task ExpiredJobsAreDeletedWithTheirOwnRetention()
    {
        await CreateExpiredData(new JobRetention(30));
        await RunNightly();
        Assert.Equal((0, 1), Count());

        await _server.Run(async services => Assert.Null(await services.GetRequiredService<IJobManager>().SaveRetention(new JobRetention(24))));
        await RunNightly();

        Assert.Equal((0, 0), Count());
        Assert.Empty(_server.OwnProblems);
    }

    [Theory]
    [InlineData("Feedback", 1, 0)]
    [InlineData("Jobs", 0, 1)]
    public async Task FailedDeletionOfOneDoesNotPreventTheOtherAndTheCare(string blocked, int feedback, int jobs)
    {
        await CreateExpiredData(JobRetention.Default);
        Server.Execute(_server.Spools, $"CREATE TRIGGER Blocked BEFORE DELETE ON {blocked} BEGIN SELECT RAISE(ABORT, 'blocked'); END;");
        Server.AddEmptySpace(_server.Spools, 3_000_000);

        await RunNightly();

        Assert.Equal((feedback, jobs), Count());
        Assert.InRange(Server.ReadEmptyPages(_server.Spools), 0, 5);
        Assert.NotEmpty(_server.OwnProblems);
        Assert.DoesNotContain(_server.Problems, problem => problem.Contains("Geheim", StringComparison.Ordinal));
    }

    private (long Feedback, long Jobs) Count()
        => (Server.Read(_server.Spools, "SELECT COUNT(*) FROM Feedback"), Server.Read(_server.Spools, "SELECT COUNT(*) FROM Jobs"));

    /// <summary>Lets the server miss the planned time, so that it catches up after the start.</summary>
    private async Task RunNightly()
    {
        // EverTask never runs the same time twice, so the run of an earlier call must be forgotten.
        Server.Execute(_server.Tasks, "DELETE FROM QueuedTasks WHERE ParentTaskId IS NOT NULL");
        Assert.Equal(1, Server.Execute(_server.Tasks, $"UPDATE QueuedTasks SET NextRunUtc = datetime('now', '-3 days') || '+00:00', ScheduledExecutionUtc = datetime('now', '-3 days') || '+00:00' WHERE TaskKey = '{TaskKey}'"));
        await _server.Run(Server.WaitForNightlyRun);
    }

    /// <summary>One feedback and one job, both closed 25 months ago.</summary>
    private Task CreateExpiredData(JobRetention retention)
        => _server.Run(async services =>
                       {
                           DateTimeOffset closed = DateTimeOffset.UtcNow.AddMonths(-25);
                           await services.GetRequiredService<FeedbackRepository>().Add(
                               new FeedbackEntry(EntityId.CreateNew(), FeedbackKind.Problem, "Geheim", null, closed, new FeedbackContext("3.2.0", "Dashboard", "/", "Edge", []), FeedbackState.Done, null, closed));
                           IJobManager manager = services.GetRequiredService<IJobManager>();
                           JobPart part = new(EntityId.CreateNew(), "Geheim", SpoolName.From("50"), SpoolCategory.From("Matt"), 1, 70m, 100m, 1);
                           Job job = new(EntityId.CreateNew(), EntityId.CreateNew(), "Geheim", "Geheim", new DateOnly(2027, 1, 8), JobUrgency.Normal, [part]);
                           Assert.Equal(JobResult.Done(false), await manager.Create(new SaveJobRequest(job, [])));
                           Assert.Equal(JobResult.Done(true), await manager.CompletePart(job.Id, part.Id));
                           Assert.Null(await manager.SaveRetention(retention));
                           Server.Execute(_server.Spools, $"UPDATE Jobs SET Completed = {closed.UtcTicks}");
                       });
}
