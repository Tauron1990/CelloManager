using CelloManager.Core.Comp;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using ColloManager.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core;

public static class BackEndExtensions
{
    /// <summary>
    ///     Key of the <see cref="ErrorDispatcher" /> of the back end. The one without a key belongs to a single user interface,
    ///     of which the host has many at the same time.
    /// </summary>
    public const string ServiceKey = "BackEnd";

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
    }
}