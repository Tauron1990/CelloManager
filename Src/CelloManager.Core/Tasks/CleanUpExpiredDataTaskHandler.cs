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
    [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher) : EverTaskHandler<CleanUpExpiredDataTask>
{
    public override async Task Handle(CleanUpExpiredDataTask backgroundTask, CancellationToken cancellationToken)
    {
        try
        {
            await repositoryStart.Completed.WaitAsync(cancellationToken).ConfigureAwait(false);
            await feedbackCleanUp.Run().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Not finished, so that EverTask repeats it after the next start.
            throw;
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Deleting expired data failed");
            errorDispatcher.Send(e);
        }
    }
}
