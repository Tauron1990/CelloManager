using EverTask.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Tasks;

/// <summary>
///     Removes the yearly task of version 3.1 and older, whose class no longer exists. EverTask would otherwise report it as
///     broken. Starting comes before the start of every service, so EverTask never sees the task.
/// </summary>
public sealed class YearlyTaskRemoval(IServiceScopeFactory scopeFactory, ILogger<YearlyTaskRemoval> logger) : IHostedLifecycleService
{
    private const string TypePrefix = "CelloManager.Core.Tasks.CleanUpDatabaseTask,";

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        try
        {
            AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                ITaskStorage storage = scope.ServiceProvider.GetRequiredService<ITaskStorage>();

                // Planned runs before their schedule: its removal deletes them as well, and then they could not be found.
                QueuedTask[] tasks = await storage.Get(task => task.Type.StartsWith(TypePrefix), cancellationToken).ConfigureAwait(false);
                foreach (QueuedTask task in tasks.OrderBy(task => task.ParentTaskId is null))
                {
                    await storage.Remove(task.Id, cancellationToken).ConfigureAwait(false);
                }

                if(tasks.Length > 0)
                {
                    logger.LogInformation(new EventId(14007, "YearlyTaskRemoved"), "The yearly task for the databases was removed");
                }
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The server works without the removal; it is repeated at the next start.
            logger.LogError(new EventId(14008, "YearlyTaskRemovalFailed"), exception, "The yearly task for the databases could not be removed");
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
