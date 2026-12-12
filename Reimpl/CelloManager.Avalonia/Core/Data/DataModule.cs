using System.IO;
using CelloManager.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Data;

public static class DataModule
{
    public static void Config(IServiceCollection services)
    {
        services.AddDbContextFactory<SpoolDataBase>(conf =>
                                                    {
                                                        conf.UseSqlite(new SqliteConnectionStringBuilder
                                                                       {
                                                                           Pooling = true,
                                                                           DataSource = Path.Combine(DataOperationManager.DatabaseDic, "spools.db"),
                                                                       }.ConnectionString);
                                                    });
        services.AddSingleton<DataOperationManager>();
        services.AddSingleton<SpoolRepository>();
        services.AddSingleton<OptionsRepository>();
        services.AddSingleton<ErrorDispatcher>();
    }
}