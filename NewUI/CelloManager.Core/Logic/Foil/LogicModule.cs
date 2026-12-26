using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Logic.Foil;

public static class LogicModule
{
    public static void Config(IServiceCollection services)
    {
        services
           .AddHostedService<RepositoryStartUp>()
           .AddSingleton<IOrderManager, OrderManager>()
           .AddScoped<ISpoolManager, SpoolManager>()
           .AddScoped<ISpoolPriceManager, SpoolPriceManager>();
    }
}