using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class StockHistoryManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/stock-history-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapGet("/movements", GetMovements);
                        api.MapPut("/settings", SaveSettings);
                    });
            });
    }

    private static async Task<Results<Ok<StockMovementPage>, ProblemHttpResult>> GetMovements(
        [FromServices] IStockHistoryManager manager,
        [FromQuery] EntityId? foil,
        [FromQuery] StockMovementGroup? group,
        [FromQuery] long? before,
        [FromQuery] long? from)
    {
        // The binding also accepts numbers that name no group.
        if(group is { } value && !Enum.IsDefined(value))
        {
            return TypedResults.Problem("The group is unknown.", statusCode: StatusCodes.Status400BadRequest);
        }

        return TypedResults.Ok(await manager.GetMovements(new StockMovementQuery(foil, group, before, from)).ConfigureAwait(false));
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> SaveSettings(
        [FromServices] IStockHistoryManager manager,
        [FromBody] UndoSettings settings)
    {
        ErrorMessage? error = await manager.SaveSettings(settings).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }
}
