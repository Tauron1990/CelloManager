using System.Runtime.ExceptionServices;
using CelloManager.Core.Tasks;
using CelloManager.Data;
using ColloManager.Services;
using EverTask.Logging.Serilog;
using EverTask.Storage.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Data;

public static class DataModule
{
    public static void Config(IServiceCollection services, string? databaseDirectory = null)
        => Config(services, CreateConfiguration(databaseDirectory));

    /// <summary>Returns the folder of all databases; the user's production folder if none is configured.</summary>
    public static string GetDirectory(string? databaseDirectory)
        => string.IsNullOrWhiteSpace(databaseDirectory) ? DataOperationManager.DatabaseDic : Path.GetFullPath(databaseDirectory);

    internal static void Config(IServiceCollection services, DataModuleConfiguration? configuration)
    {
        string spoolDatabasePath = configuration?.SpoolDatabasePath ?? Path.Combine(DataOperationManager.DatabaseDic, "spools.db");
        string taskDatabasePath = configuration?.TaskDatabasePath ?? Path.Combine(DataOperationManager.DatabaseDic, "tasks.db");

        services.AddDbContext<SpoolDataBase>(options =>
                                             {
                                                 options.UseSqlite(AssembleConnectionString(spoolDatabasePath));
                                                 if(configuration?.DatabaseInterceptor is { } interceptor)
                                                 {
                                                     options.AddInterceptors(interceptor);
                                                 }
                                             });
        services.AddEverTask(c => c.RegisterTasksFromAssembly(typeof(DataModule).Assembly))
                .AddSerilog()
                .AddSqliteStorage(AssembleConnectionString(taskDatabasePath));

        services.AddSingleton<DataOperationManager>();
        services.AddSingleton<SpoolRepository>();
        services.AddSingleton<OptionsRepository>();
        services.AddSingleton<FeedbackRepository>();
        services.AddSingleton<RepositoryStart>();
        services.AddSingleton<BackgroundWork>();
        services.AddSingleton(provider => new ServerDatabase(
                                  spoolDatabasePath,
                                  action => RunAsWorkItem(provider.GetRequiredService<DataOperationManager>(), action)));
        services.AddSingleton(new ServerDatabase(taskDatabasePath, action => action()));
        services.AddHostedService<YearlyTaskRemoval>();
        services.AddKeyedSingleton<ErrorDispatcher>(BackEndExtensions.ServiceKey);
    }

    /// <summary>Lets all other operations wait, which would otherwise find the database locked.</summary>
    private static async Task RunAsWorkItem(DataOperationManager manager, Func<Task> action)
    {
        // Kept from the worker, which would log it a second time.
        ExceptionDispatchInfo? error = null;
        DatabaseWorkitem workItem = new(
            async _ =>
            {
                try
                {
                    await action().ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    error = ExceptionDispatchInfo.Capture(exception);
                }
            },
            _ => { });
        await manager.RunItem(workItem).ConfigureAwait(false);
        error?.Throw();
    }

    private static DataModuleConfiguration? CreateConfiguration(string? databaseDirectory)
    {
        if(string.IsNullOrWhiteSpace(databaseDirectory))
        {
            return null;
        }

        string directory = Directory.CreateDirectory(databaseDirectory).FullName;
        return new DataModuleConfiguration(Path.Combine(directory, "spools.db"), Path.Combine(directory, "tasks.db"));
    }

    private static string AssembleConnectionString(string databasePath) => new SqliteConnectionStringBuilder
                                                                           {
                                                                               Pooling = true,
                                                                               DataSource = databasePath,
                                                                           }.ConnectionString;
}