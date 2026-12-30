using CelloManager.Core.Comp;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Foil;
using ColloManager.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CelloManager.Core;

public static class BackEndExtensions
{
    /// <param name="services">The service collection to extend.</param>
    /// <param name="databaseDirectory">
    ///     Directory for all databases; the user's production directory is used when null or
    ///     blank.
    /// </param>
    /// <param name="importDirectories">
    ///     Directories from which files may be imported; the default import directory is used when
    ///     null or empty.
    /// </param>
    public static void AddBackEndServices(this IServiceCollection services, string? databaseDirectory = null, IEnumerable<string?>? importDirectories = null)
    {
        DataModule.Config(services, databaseDirectory);
        LogicModule.Config(services, importDirectories);
        CompModule.Config(services);

        services.TryAddSingleton<ErrorDispatcher>();
    }
}