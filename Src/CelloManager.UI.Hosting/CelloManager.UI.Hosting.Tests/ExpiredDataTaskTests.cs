// ReSharper disable All

using CelloManager.Core;
using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using EverTask.Storage;
using EverTask.Storage.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>The daily task with the real scheduler and disposable databases.</summary>
public sealed class ExpiredDataTaskTests : IAsyncDisposable
{
    private const string TaskKey = "Clean-Up-Expired-Data";

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly string _directory = Directory.CreateTempSubdirectory("CelloManager.Tests-").FullName;

    [Fact]
    public async Task TaskIsPlannedOnceForTheNextDay()
    {
        await RunServer(_ => Task.CompletedTask);

        await RunServer(async services =>
                        {
                            QueuedTask task = Assert.Single(await GetTasks(services));
                            Assert.InRange(task.NextRunUtc!.Value, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1).AddMinutes(1));
                        });
    }

    [Fact]
    public async Task MissedRunIsCaughtUpOnceAfterTheStart()
    {
        await RunServer(async services =>
                        {
                            FeedbackRepository repository = services.GetRequiredService<FeedbackRepository>();
                            await repository.Add(CreateClosed("Abgelaufen", DateTimeOffset.UtcNow.AddMonths(-25)));
                            await repository.Add(CreateClosed("Noch nicht abgelaufen", DateTimeOffset.UtcNow.AddMonths(-23)));
                        });
        await MissRun(TimeSpan.FromDays(3));

        await RunServer(async services =>
                        {
                            FeedbackRepository repository = services.GetRequiredService<FeedbackRepository>();
                            await WaitFor(() => Task.FromResult(repository.GetAll().Count == 1));
                            Assert.Equal("Noch nicht abgelaufen", repository.GetAll()[0].Text);
                            await WaitFor(async () => (await GetTasks(services)) is [{ NextRunUtc: { } next }] && next > DateTimeOffset.UtcNow);
                        });
    }

    public ValueTask DisposeAsync()
    {
        // Pooled connections keep the database files locked on Windows.
        SqliteConnection.ClearAllPools();
        Directory.Delete(_directory, true);
        return ValueTask.CompletedTask;
    }

    private static FeedbackEntry CreateClosed(string text, DateTimeOffset closed)
        => new(EntityId.CreateNew(), FeedbackKind.Problem, text, null, closed, new FeedbackContext("3.2.0", "Dashboard", "/", "Edge", []), FeedbackState.Done, null, closed);

    private static async Task<QueuedTask[]> GetTasks(IServiceProvider services)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SqliteTaskStoreContext>()
                          .QueuedTasks.AsNoTracking().Where(task => task.TaskKey == TaskKey).ToArrayAsync(TestContext.Current.CancellationToken);
    }

    private static async Task WaitFor(Func<Task<bool>> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Limit);
        while (!await condition())
        {
            await Task.Delay(50, timeout.Token);
        }
    }

    /// <summary>Simulates a server that was switched off at the planned time.</summary>
    private async Task MissRun(TimeSpan delay)
    {
        await using ServiceProvider services = CreateServices().BuildServiceProvider();
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        DateTimeOffset missed = DateTimeOffset.UtcNow - delay;
        int changed = await scope.ServiceProvider.GetRequiredService<SqliteTaskStoreContext>()
                                 .QueuedTasks.Where(task => task.TaskKey == TaskKey)
                                 .ExecuteUpdateAsync(
                                      update => update.SetProperty(task => task.NextRunUtc, missed).SetProperty(task => task.ScheduledExecutionUtc, missed),
                                      TestContext.Current.CancellationToken);
        Assert.Equal(1, changed);
    }

    private async Task RunServer(Func<IServiceProvider, Task> action)
    {
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(null);
        foreach (ServiceDescriptor service in CreateServices())
        {
            builder.Services.Add(service);
        }

        using IHost host = builder.Build();
        await host.StartAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
        try
        {
            await action(host.Services);
        }
        finally
        {
            await host.StopAsync(TestContext.Current.CancellationToken).WaitAsync(Limit, TestContext.Current.CancellationToken);
        }
    }

    private ServiceCollection CreateServices()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddBackEndServices(_directory);
        return services;
    }
}
