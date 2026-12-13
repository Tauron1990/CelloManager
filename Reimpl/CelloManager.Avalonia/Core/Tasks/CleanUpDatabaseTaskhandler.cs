using System;
using System.Threading;
using System.Threading.Tasks;
using CelloManager.Core.Data;
using CelloManager.Data;
using EverTask.Abstractions;
using EverTask.Storage.Sqlite;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;

namespace CelloManager.Core.Tasks;

[UsedImplicitly(ImplicitUseKindFlags.InstantiatedNoFixedConstructorSignature, Reason = "Registrated via Reflection")]
public class CleanUpDatabaseTaskhandler(
    SpoolDataBase dataBase, 
    SqliteTaskStoreContext taskstore,
    ErrorDispatcher errorDispatcher) : EverTaskHandler<CleanUpDatabaseTask>
{
    public override async Task Handle(CleanUpDatabaseTask backgroundTask, CancellationToken cancellationToken)
    {
        try
        {
            await dataBase.Database.ExecuteSqlAsync($"VACUUM;", cancellationToken: cancellationToken).ConfigureAwait(false);
            await taskstore.Database.ExecuteSqlAsync($"VACUUM;", cancellationToken: cancellationToken).ConfigureAwait(false);
            Logger.LogInformation("Database VACUUM completed successfully");
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Database VACUUM failed");
            errorDispatcher.Send(e);   
        }
    }
}