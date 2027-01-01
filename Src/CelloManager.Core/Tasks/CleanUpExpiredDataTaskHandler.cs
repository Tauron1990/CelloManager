using CelloManager.Core.Logic.Databases;
using CelloManager.Core.Logic.Feedback;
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
    BackgroundWork backgroundWork,
    DatabaseCareManager databaseCare,
    [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher) : EverTaskHandler<CleanUpExpiredDataTask>
{
    public override async Task Handle(CleanUpExpiredDataTask backgroundTask, CancellationToken cancellationToken)
    {
        // If the server stops before, the task is not finished, so that EverTask repeats it after the next start.
        await repositoryStart.Completed.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using IDisposable work = backgroundWork.Begin(BackgroundWorkKind.ExpiredData);
            await feedbackCleanUp.Run().ConfigureAwait(false);
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Deleting expired data failed");
            errorDispatcher.Send(e);
        }

        // Afterwards, because deleting leaves empty space, and also if it has failed.
        await databaseCare.RunNightly().ConfigureAwait(false);
    }
}
