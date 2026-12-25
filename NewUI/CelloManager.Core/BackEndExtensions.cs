using CelloManager.Core.Comp;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using ColloManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CelloManager.Core;

public static class BackEndExtensions
{
    public static void AddBackEndServices(this IServiceCollection services)
    {
        DataModule.Config(services);
        LogicModule.Config(services);
        CompModule.Config(services);
        
        services.TryAddSingleton<ErrorDispatcher>();
    }
}