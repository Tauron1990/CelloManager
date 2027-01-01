using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class OrderLevelManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/order-level-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(api => api.MapPut("/settings", SaveSettings));
            });
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> SaveSettings(
        [FromServices] IOrderLevelManager manager,
        [FromBody] OrderLevelSettings settings)
    {
        // Properties missing in the JSON are null in spite of their type.
        if(settings.Levels is null || settings.Levels.Any(level => level is null))
        {
            return TypedResults.Problem("The levels are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        ErrorMessage? error = await manager.SaveSettings(settings).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }
}
