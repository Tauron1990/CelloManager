using ColloManager.Services.Logic;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Logic;

public static class LogicModule
{
    public static void Config(IServiceCollection services)
    {
        services
           .AddHostedService<RepositoryStartUp>()
           .AddScoped<ISpoolManager, SpoolManager>()
           .AddScoped<IOrderManager, OrderManager>()
           .AddScoped<ISpoolPriceManager, SpoolPriceManager>();
    }
}