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
                        b.MapGet("/", GetAll);
                        b.MapPost("/place-order", PlaceOrder);
                        b.MapPost("/compled", CompledOrder);
                    });
            });
    }

    private static Task<PendingOrder> GetAll([FromServices] IOrderManager orderManager) => orderManager.GetAll();

    private static Task<bool> PlaceOrder([FromServices] IOrderManager orderManager) => orderManager.PlaceOrder();

    private static async Task<Results<Ok, NotFound, ProblemHttpResult>> CompledOrder(
        [FromServices] IOrderManager orderManager,
        [FromBody] CompledOrderRequest request)
    {
        // Properties missing in the JSON leave the id uninitialized, which would throw on first access.
        if (request.Order is not { Spools: not null } order || !order.Id.IsInitialized())
        {
            return TypedResults.Problem("An order with id and spools is required.", statusCode: 400);
        }

        bool completed = await orderManager.CompledOrder(order, request.SkipApplying).ConfigureAwait(false);
        return completed ? TypedResults.Ok() : TypedResults.NotFound();
    }
}