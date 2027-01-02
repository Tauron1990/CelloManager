using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class DocumentManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/document-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapGet("/stock-list", ([FromServices] IDocumentManager manager) => Respond(manager.CreateStockList()));
                        api.MapGet("/count-list", ([FromServices] IDocumentManager manager) => Respond(manager.CreateCountList()));
                        api.MapGet("/order/{orderId}", ([FromServices] IDocumentManager manager, [FromRoute] EntityId orderId) => Respond(manager.CreateOrder(orderId)));
                        api.MapGet("/orders", ([FromServices] IDocumentManager manager) => Respond(manager.CreateOrders()));
                        DocumentView.MapEndpoints(api);
                    });
            });
    }

    private static async Task<Results<Ok<PdfFile>, UnprocessableEntity<ErrorMessage>>> Respond(Task<PdfFileResult> creation)
        => await creation.ConfigureAwait(false) switch
        {
            PdfFile file => TypedResults.Ok(file),
            ErrorMessage error => TypedResults.UnprocessableEntity(error),
        };
}
