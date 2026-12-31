using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

/// <summary>Accepts neither an address nor a version, so that a browser can only start the update that the server found.</summary>
public static class UpdateManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/update-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapPost("/check", Check);
                        api.MapPost("/install", Install);
                    });
            });
    }

    private static async Task<Ok> Check([FromServices] IUpdateManager manager)
    {
        await manager.Check().ConfigureAwait(false);
        return TypedResults.Ok();
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> Install([FromServices] IUpdateManager manager)
        => await manager.Install().ConfigureAwait(false) is { } error ? TypedResults.UnprocessableEntity(error) : TypedResults.Ok();
}
