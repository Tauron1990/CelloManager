using System.Text.Json;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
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
        collection.AddTransient<IEventApiConnection>(sp => GetSseService<IEventApiConnection>(sp, baseAdress, "/api/Events"));
        
        collection.AddTransient(GetRestService<ISpoolManagerApi>(baseAdress, "/api/spoolmanager"));
        collection.AddTransient(GetRestService<ISpoolPriceManagerApi>(baseAdress, "api/spool-price-manager"));
        collection.AddTransient(GetRestService<IOrderManagerApi>(baseAdress, "api/order-manager"));

        collection.AddSingleton<IEventApi, EventApi>();
        collection.AddScoped<ISpoolManager, SpoolManagerApi>();
        collection.AddScoped<ISpoolPriceManager, SpoolPriceManagerApi>();
        collection.AddScoped<IOrderManager, OrderManagerApi>();
    }
    
    private static Func<IServiceProvider, TService> GetRestService<TService>(string basePath, string path) 
        => sp => RestService.For<TService>($"{basePath}{path}", sp.GetRequiredService<RestApiSettings>());

    private static TService GetSseService<TService>(IServiceProvider sp, string basePath, string path)
    {
        Uri url = new($"{basePath}{path}");
        SseConnection con = new(sp.GetRequiredService<HttpClient>(), url, new SseConnectionOptions{ AutoReconnect = true, ShareConnection = true });
        return SseService.For<TService>(con);
    }
}