using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class DatabaseCareManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/database-care-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapPost("/measure", Measure);
                        api.MapPost("/compact/{runId}", Compact);
                    });
            });
    }

    private static async Task<Ok> Measure([FromServices] IDatabaseCareManager manager)
    {
        await manager.Measure().ConfigureAwait(false);
        return TypedResults.Ok();
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Compact([FromServices] IDatabaseCareManager manager, EntityId runId)
    {
        if(!runId.IsInitialized())
        {
            return TypedResults.Problem("The id is required.", statusCode: StatusCodes.Status400BadRequest);
        }

        return await manager.Compact(runId).ConfigureAwait(false) is { } error ? TypedResults.UnprocessableEntity(error) : TypedResults.Ok();
    }
}
