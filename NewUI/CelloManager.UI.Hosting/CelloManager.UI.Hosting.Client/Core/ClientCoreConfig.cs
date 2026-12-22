using System.Text.Json;
using Microsoft.Extensions.Options;
using Observables.RestAPI;
using Observables.Sse;

namespace CelloManager.UI.Hosting.Client.Core;

public static class ClientCoreConfig
{
    public static void Config(IServiceCollection collection, string baseAdress)
    {
        collection.AddScoped<HttpClient>();
        collection.AddTransient<RestApiSettings>(sp => new RestApiSettings { ContentSerializer = new SystemTextJsonContentSerializer(sp.GetRequiredService<IOptions<JsonSerializerOptions>>().Value)});
        collection.AddTransient<IEventApi>(sp => GetSseService<IEventApi>(sp, baseAdress, "/api/Events"));
        collection.AddTransient<ISpoolManagerApi>(sp => RestService.For<ISpoolManagerApi>($"{baseAdress}/api/spoolmanager", sp.GetRequiredService<RestApiSettings>()));
    }

    private static TService GetSseService<TService>(IServiceProvider sp, string basePath, string path)
    {
        Uri url = new($"{basePath}{path}");
        SseConnection con = new(sp.GetRequiredService<HttpClient>(), url);
        return SseService.For<TService>(con);
    }
}