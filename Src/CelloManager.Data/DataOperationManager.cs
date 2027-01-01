using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.Data;

[Disposable]
public sealed partial class DataOperationManager
{
    private readonly ILogger<DataOperationManager> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Task _workerThread;

    [Dispose] private readonly BlockingCollection<InternalWorkItem> _workitems = new();

    private bool _needMigration = true;

    public DataOperationManager(ILogger<DataOperationManager> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _workerThread = Task.Run(ProcessItems);
    }

    public static string DatabaseDic
    {
        get
        {
            // Without DoNotVerify Linux returns an empty path if the folder does not exist yet.
            string databaseDic = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify),
                "Tauron", "CelloManager");
            if(!Directory.Exists(databaseDic))
            {
                Directory.CreateDirectory(databaseDic);
            }

            return databaseDic;
        }
    }

    public async Task Shutdown()
    {
        _workitems.CompleteAdding();
        await _workerThread.ConfigureAwait(false);
    }

    public async Task<int> RunItem(DatabaseWorkitem item)
    {
        ThrowIfDisposed();

        InternalWorkItem internalItem = new(item);

        try
        {
            _workitems.Add(internalItem);
        }
        catch (InvalidOperationException)
        {
            _logger.LogDebug(new EventId(1001, "WorkItemRejected"), "Database work item rejected because the worker is shutting down");
            throw;
        }

        _logger.LogDebug(new EventId(1002, "WorkItemQueued"), "Database work item queued; {PendingWorkItemCount} items pending", _workitems.Count);

        return await internalItem.TaskSource.Task.ConfigureAwait(false);
    }

    public async Task<IEnumerable<TSelector>> Query<TData, TSelector>(
        Func<SpoolDataBase, DbSet<TData>> setSelector,
        Func<IQueryable<TData>, IQueryable<TSelector>> converter)
        where TData : class
    {
        ThrowIfDisposed();

        List<TSelector>? result = null;

        DatabaseWorkitem workItem = new(
            async db =>
            {
                DbSet<TData> set = setSelector(db);
                IQueryable<TSelector> selector = converter(set.AsNoTracking());
                result = await selector.ToListAsync().ConfigureAwait(false);
            },
            _ => { });

        await RunItem(workItem).ConfigureAwait(false);

        return result!;
    }

    private async Task ProcessItems()
    {
        _logger.LogInformation(new EventId(1000, "WorkerStarted"), "Database worker started");

        await Task.Yield();

        foreach (InternalWorkItem workitem in _workitems.GetConsumingEnumerable())
        {
            var changes = 0;

            try
            {
                await CreateDatabase(
                    async dataBase =>
                    {
                        await workitem.Item.Worker(dataBase).ConfigureAwait(false);

                        changes = await dataBase.SaveChangesAsync().ConfigureAwait(false);
                        _logger.LogDebug(new EventId(1003, "WorkItemCommitted"), "Database work item committed");
                    }).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                _logger.LogError(new EventId(1004, "WorkItemFailed"), e, "Database work item failed");
                try
                {
                    workitem.Item.ErrorReporter(e);
                }
                catch (Exception callbackException)
                {
                    _logger.LogError(new EventId(1005, "ErrorReporterFailed"), callbackException, "Database work item error callback failed");
                }

                workitem.TaskSource.TrySetException(e);
            }
            finally
            {
                workitem.TaskSource.TrySetResult(changes);
            }
        }
    }

    private async Task CreateDatabase(Func<SpoolDataBase, Task> runner)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();

        SpoolDataBase dataBase = scope.ServiceProvider.GetRequiredService<SpoolDataBase>();

        if(_needMigration)
        {
            _logger.LogInformation(new EventId(1010, "MigrationStarted"), "Database migration started");

            IEnumerable<string> migrations = await dataBase.Database.GetPendingMigrationsAsync().ConfigureAwait(false);
            if(migrations.Any())
            {
                await RemoveStaleMigrationLock(dataBase).ConfigureAwait(false);
                await dataBase.Database.MigrateAsync().ConfigureAwait(false);
            }

            _needMigration = false;
            _logger.LogInformation(new EventId(1011, "MigrationCompleted"), "Database migration completed");
        }

        _logger.LogDebug(new EventId(1012, "DatabaseReady"), "Database initialized and ready");

        await runner(dataBase).ConfigureAwait(false);
    }

    // EF Core waits forever for a lock that a killed process has left behind. Only one server uses the database, and each
    // migration is a transaction of its own, so an existing lock protects nothing.
    private async Task RemoveStaleMigrationLock(SpoolDataBase dataBase)
    {
        // The check must not create a missing database file, because MigrateAsync also configures a new one.
        if(!await dataBase.Database.CanConnectAsync().ConfigureAwait(false)
        || await dataBase.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE name = '__EFMigrationsLock'").SingleAsync().ConfigureAwait(false) == 0)
        {
            return;
        }

        if(await dataBase.Database.ExecuteSqlRawAsync("DELETE FROM \"__EFMigrationsLock\"").ConfigureAwait(false) > 0)
        {
            _logger.LogWarning(new EventId(1013, "MigrationLockRemoved"), "The lock of an interrupted database migration was removed");
        }
    }

    private readonly record struct InternalWorkItem(DatabaseWorkitem Item, TaskCompletionSource<int> TaskSource)
    {
        public InternalWorkItem(DatabaseWorkitem item)
            : this(item, new TaskCompletionSource<int>())
        {
        }
    }
}