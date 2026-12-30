using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

// ReSharper disable ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract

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

    private static async Task<PriceDefinition?> Find([FromServices] ISpoolPriceManager manager, [FromRoute] PriceName name)
    {
        Maybe<PriceDefinition> result = await manager.Find(name).ConfigureAwait(false);
        return result is PriceDefinition definition ? definition : null;
    }

    private static async Task<Results<Ok, ProblemHttpResult>> Update([FromServices] ISpoolPriceManager manager, [FromBody] PriceDefinition definition)
    {
        // Properties missing in the JSON leave the value objects uninitialized, which would throw on first access.
        if(definition.Name is null || !definition.Price.IsInitialized() || !definition.Lenght.IsInitialized())
        {
            return TypedResults.Problem("Name, price and lenght are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        await manager.Update(definition).ConfigureAwait(false);
        return TypedResults.Ok();
    }
}