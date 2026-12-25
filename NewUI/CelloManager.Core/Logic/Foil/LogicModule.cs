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
           .AddScoped<ISpoolManager, SpoolManager>()
           .AddScoped<IOrderManager, OrderManager>()
           .AddScoped<ISpoolPriceManager, SpoolPriceManager>();
    }
}