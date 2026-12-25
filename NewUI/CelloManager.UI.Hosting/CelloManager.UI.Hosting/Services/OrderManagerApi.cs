using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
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
    
    private static Task<PendingOrder> GetAll([FromServices]IOrderManager orderManager) => orderManager.GetAll();

    private static Task<bool> PlaceOrder([FromServices]IOrderManager orderManager) => orderManager.PlaceOrder();
    
    private static Task CompledOrder([FromServices]IOrderManager orderManager, [FromBody]CompledOrderRequest request) 
        => orderManager.CompledOrder(request.Order, request.SkipApplying);
}