using System.Collections.Immutable;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class OrderManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/order-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    b =>
                    {
                        b.MapPost("/place-order", PlaceOrder);
                        b.MapPost("/compled", CompledOrder);
                        b.MapPost("/place-custom-order", PlaceCustomOrder);
                        b.MapGet("/missing-positions", GetMissingPositions);
                    });
            });
    }

    private static async Task<PendingOrder?> PlaceOrder([FromServices] IOrderManager orderManager)
        => await orderManager.PlaceOrder().ConfigureAwait(false) is PendingOrder order ? order : null;

    private static async Task<Results<Ok<PendingOrder>, ProblemHttpResult>> PlaceCustomOrder(
        [FromServices] IOrderManager orderManager,
        [FromBody] PlaceCustomOrderRequest request)
    {
        if(!OrderPosition.AreValid(request.Positions))
        {
            return TypedResults.Problem("Positions with name, category and a valid amount are required, each foil once.", statusCode: 400);
        }

        return TypedResults.Ok(await orderManager.PlaceCustomOrder(request.Positions).ConfigureAwait(false));
    }

    private static Task<ImmutableList<OrderPosition>> GetMissingPositions([FromServices] IOrderManager orderManager)
        => orderManager.GetMissingPositions();

    private static async Task<Results<Ok, NotFound, ProblemHttpResult>> CompledOrder(
        [FromServices] IOrderManager orderManager,
        [FromBody] CompledOrderRequest request)
    {
        // Properties missing in the JSON leave the id uninitialized, which would throw on first access.
        if(request.Order is not { Spools: not null } order || !order.Id.IsInitialized())
        {
            return TypedResults.Problem("An order with id and spools is required.", statusCode: 400);
        }

        if(request.Delivered is not null && !MatchesOrder(order, request.Delivered))
        {
            return TypedResults.Problem("The delivery must contain a valid amount for every ordered spool exactly once.", statusCode: 400);
        }

        bool completed = await orderManager.CompledOrder(order, request.SkipApplying, request.Delivered).ConfigureAwait(false);
        return completed ? TypedResults.Ok() : TypedResults.NotFound();
    }

    private static bool MatchesOrder(PendingOrder order, ImmutableList<DeliveredSpool> delivered)
    {
        // Missing JSON properties leave the values uninitialized, and -1 (NotSet) passes the deserialization.
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        if(delivered.Any(spool => spool is null || !spool.SpoolId.IsInitialized() || !spool.Amount.IsInitialized() || spool.Amount.Value < 0))
        {
            return false;
        }

        HashSet<EntityId> ordered = [.. order.Spools.SelectMany(list => list.Spools).Select(spool => spool.SpoolId)];
        return delivered.Count == ordered.Count && ordered.SetEquals(delivered.Select(spool => spool.SpoolId));
    }
}