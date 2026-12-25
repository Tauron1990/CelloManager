using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class SpoolPriceManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/spool-price-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    builder =>
                    {
                        builder.MapGet("/price/{name}", Find);
                        builder.MapPost("/update", Update);
                    });
            });
    }

    private static Task<Maybe<PriceDefinition>> Find([FromServices] ISpoolPriceManager manager, [FromRoute] PriceName name)
        => manager.Find(name);

    private static Task Update([FromServices]ISpoolPriceManager manager, [FromBody]PriceDefinition definition)
        => manager.Update(definition);
}