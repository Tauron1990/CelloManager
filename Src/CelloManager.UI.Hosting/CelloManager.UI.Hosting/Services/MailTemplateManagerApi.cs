using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class MailTemplateManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/mail-template-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(
                    api =>
                    {
                        api.MapPut("/save", Save);
                        api.MapDelete("/delete/{id}", Delete);
                        api.MapPost("/preview", Preview);
                        api.MapPost("/create", CreateMail);
                    });
            });
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Save(
        [FromServices] IMailTemplateManager manager,
        [FromBody] MailTemplate template)
    {
        if(!template.IsComplete())
        {
            return IncompleteTemplate();
        }

        ErrorMessage? error = await manager.Save(template).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }

    private static async Task<Results<Ok, NotFound, ProblemHttpResult>> Delete([FromServices] IMailTemplateManager manager, [FromRoute] EntityId id)
    {
        if(!id.IsInitialized())
        {
            return BadRequest("A template id is required.");
        }

        return await manager.Delete(id).ConfigureAwait(false) ? TypedResults.Ok() : TypedResults.NotFound();
    }

    private static async Task<Results<Ok<MailPreview>, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Preview(
        [FromServices] IMailTemplateManager manager,
        [FromBody] MailTemplate template)
    {
        if(!template.IsComplete())
        {
            return IncompleteTemplate();
        }

        return await manager.Preview(template).ConfigureAwait(false) switch
        {
            MailPreview preview => TypedResults.Ok(preview),
            ErrorMessage error => TypedResults.UnprocessableEntity(error),
        };
    }

    private static async Task<Results<Ok<OrderMail>, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> CreateMail(
        [FromServices] IMailTemplateManager manager,
        [FromBody] CreateMailRequest request)
    {
        // Properties missing in the JSON are null or uninitialized in spite of their type.
        if(!request.TemplateId.IsInitialized() || request.Input is null || !request.Input.IsComplete())
        {
            return BadRequest("A template id and the complete input are required.");
        }

        return await manager.CreateMail(request.TemplateId, request.Input).ConfigureAwait(false) switch
        {
            OrderMail mail => TypedResults.Ok(mail),
            ErrorMessage error => TypedResults.UnprocessableEntity(error),
        };
    }

    private static ProblemHttpResult IncompleteTemplate() => BadRequest("The template is incomplete.");

    private static ProblemHttpResult BadRequest(string detail) => TypedResults.Problem(detail, statusCode: StatusCodes.Status400BadRequest);
}
