using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class OrderMailManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/order-mail-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapGet("/create/{orderId}", CreateMail);
                        api.MapPost("/settings", SaveSettings);
                    });
            });
    }

    private static async Task<Results<Ok<OrderMail>, UnprocessableEntity<ErrorMessage>>> CreateMail([FromServices] IOrderMailManager manager, [FromRoute] EntityId orderId)
        => await manager.CreateMail(orderId).ConfigureAwait(false) switch
        {
            OrderMail mail => TypedResults.Ok(mail),
            ErrorMessage error => TypedResults.UnprocessableEntity(error),
        };

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> SaveSettings(
        [FromServices] IOrderMailManager manager,
        [FromBody] OrderMailSettings settings)
    {
        // Properties missing in the JSON are null in spite of their type.
        if(settings is not { Recipient: not null, Subject: not null, Salutation: not null, Template: not null })
        {
            return TypedResults.Problem("Recipient, subject, salutation and template are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        ErrorMessage? error = await manager.SaveSettings(settings).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }
}
