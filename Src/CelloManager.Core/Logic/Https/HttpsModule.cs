using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.DependencyInjection;

namespace CelloManager.Core.Logic.Https;

public static class HttpsModule
{
    /// <param name="services">The service collection to extend.</param>
    /// <param name="start">The settings with which the server starts.</param>
    /// <param name="environment">Names, addresses and ports of the server.</param>
    public static void Config(IServiceCollection services, HttpsStart start, HttpsEnvironment environment)
        => services.AddSingleton(start)
                   .AddSingleton(environment)
                   .AddSingleton<HttpsServer>()
                   .AddScoped<IHttpsManager, HttpsManager>()
                   .AddHostedService<HttpsService>();
}
