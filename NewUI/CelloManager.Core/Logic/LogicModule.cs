using CelloManager.Core.Logic.Foil;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Logic;

public static class LogicModule
{
    public static void Config(IServiceCollection services, IEnumerable<string?>? importDirectories = null)
    {
        services
           .AddHostedService<RepositoryStartUp>()
           .AddSingleton(new ImportFileResolver(importDirectories))
           .AddSingleton<IOrderManager, OrderManager>()
           .AddSingleton<ISpoolManager, SpoolManager>()
           .AddSingleton<ISpoolPriceManager, SpoolPriceManager>();
    }
}