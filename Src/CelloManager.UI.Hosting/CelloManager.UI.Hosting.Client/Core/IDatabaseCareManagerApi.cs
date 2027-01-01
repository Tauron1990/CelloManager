using ColloManager.Services.Data;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IDatabaseCareManagerApi
{
    [Post("/measure")]
    Task Measure();

    [Post("/compact/{runId}")]
    Task Compact(EntityId runId);
}
