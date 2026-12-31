using CelloManager.Data;
using ColloManager.Services;
using EverTask.Abstractions;
using EverTask.Storage.Sqlite;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Tasks;

[UsedImplicitly(ImplicitUseKindFlags.InstantiatedNoFixedConstructorSignature, Reason = "Registrated via Reflection")]
public class CleanUpDatabaseTaskhandler(
    SpoolDataBase dataBase,
    SqliteTaskStoreContext taskstore,
    [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher) : EverTaskHandler<CleanUpDatabaseTask>
{
    public override async Task Handle(CleanUpDatabaseTask backgroundTask, CancellationToken cancellationToken)
    {
        try
        {
            await dataBase.Database.ExecuteSqlAsync($"VACUUM;", cancellationToken).ConfigureAwait(false);
            await taskstore.Database.ExecuteSqlAsync($"VACUUM;", cancellationToken).ConfigureAwait(false);
            Logger.LogInformation("Database VACUUM completed successfully");
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Database VACUUM failed");
            errorDispatcher.Send(e);
        }
    }
}