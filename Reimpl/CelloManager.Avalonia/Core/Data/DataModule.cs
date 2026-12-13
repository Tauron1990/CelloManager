using System.IO;
using CelloManager.Data;
using EverTask.Logging.Serilog;
using EverTask.Storage.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Data;

public static class DataModule
{
    public static void Config(IServiceCollection services)
    {
        services.AddSqlite<SpoolDataBase>(AssembleConnectionString("spools.db"));
        services.AddEverTask(c => c.RegisterTasksFromAssembly(typeof(DataModule).Assembly))
                .AddSerilog()
                .AddSqliteStorage(AssembleConnectionString("tasks.db"));
        
        services.AddSingleton<DataOperationManager>();
        services.AddSingleton<SpoolRepository>();
        services.AddSingleton<OptionsRepository>();
        services.AddSingleton<ErrorDispatcher>();
    }

    private static string AssembleConnectionString(string fileName)
    {
        return new SqliteConnectionStringBuilder
        {
            Pooling = true,
            DataSource = Path.Combine(DataOperationManager.DatabaseDic, fileName),
        }.ConnectionString;
    }
}