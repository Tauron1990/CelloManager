using CelloManager.Core.Logic.Databases;
using CelloManager.Core.Logic.Feedback;
using CelloManager.Core.Logic.Jobs;
using ColloManager.Services;
using EverTask.Abstractions;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Tasks;

[UsedImplicitly(ImplicitUseKindFlags.InstantiatedNoFixedConstructorSignature, Reason = "Registered via Reflection")]
public class CleanUpExpiredDataTaskHandler(
    RepositoryStart repositoryStart,
    FeedbackCleanUp feedbackCleanUp,
    JobCleanUp jobCleanUp,
    BackgroundWork backgroundWork,
    DatabaseCareManager databaseCare,
    [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher) : EverTaskHandler<CleanUpExpiredDataTask>
{
    public override async Task Handle(CleanUpExpiredDataTask backgroundTask, CancellationToken cancellationToken)
    {
        // If the server stops before, the task is not finished, so that EverTask repeats it after the next start.
        await repositoryStart.Completed.WaitAsync(cancellationToken).ConfigureAwait(false);
        using (backgroundWork.Begin(BackgroundWorkKind.ExpiredData))
        {
            await Delete("feedback", feedbackCleanUp.Run).ConfigureAwait(false);
            await Delete("jobs", jobCleanUp.Run).ConfigureAwait(false);
        }

        // Afterwards, because deleting leaves empty space, and also if it has failed.
        await databaseCare.RunNightly().ConfigureAwait(false);
    }

    // A failure must not keep the others from running.
    private async Task Delete(string kind, Func<Task> cleanUp)
    {
        try
        {
            await cleanUp().ConfigureAwait(false);
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Deleting expired data failed: {Kind}", kind);
            errorDispatcher.Send(e);
        }
    }
}
