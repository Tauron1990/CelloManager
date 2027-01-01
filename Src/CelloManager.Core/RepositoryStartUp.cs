using CelloManager.Core.Data;
using CelloManager.Core.Tasks;
using CelloManager.Data;
using EverTask.Abstractions;
using Microsoft.Extensions.Hosting;

namespace CelloManager.Core;

public sealed class RepositoryStartUp(
    SpoolRepository spoolRepository,
    OptionsRepository optionsRepository,
    FeedbackRepository feedbackRepository,
    RepositoryStart repositoryStart,
    ITaskDispatcher taskDispatcher,
    DataOperationManager dataOperationManager) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await spoolRepository.Init().ConfigureAwait(false);
        await optionsRepository.Init().ConfigureAwait(false);
        await feedbackRepository.Init().ConfigureAwait(false);
        repositoryStart.Complete();
        await TasksInit.DispatchTasks(taskDispatcher).ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken cancellationToken) => dataOperationManager.Shutdown();
}