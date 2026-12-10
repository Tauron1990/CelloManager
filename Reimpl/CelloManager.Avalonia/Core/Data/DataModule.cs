using System;
using System.IO;
using System.Reflection;
using CelloManager.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Data;

public static class DataModule
{
    public static void Config(IServiceCollection services)
    {
        services.AddSingleton(DataOperationManagerFactory);
        services.AddSingleton<SpoolRepository>();
        services.AddSingleton<ErrorDispatcher>();
    }

    private static DataOperationManager DataOperationManagerFactory(IServiceProvider sp)
    {
        return new DataOperationManager(
            sp.GetRequiredService<ILogger<DataOperationManager>>(), 
            Path.Combine(DataOperationManager.DatabaseDic, $"spools.{Assembly.GetExecutingAssembly().GetName().Version?.ToString(4)}.db"));
    }
}