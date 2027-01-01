using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class FeedbackManagerApi
{
    private const string Title = "Rückmeldung";

    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/feedback-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(MapEndpoints);
            });
    }

    private static void MapEndpoints(IEndpointRouteBuilder api)
    {
        api.MapGet("/access", GetAccess);
        api.MapGet("/expiring/{months:int}", CountExpiring);
        api.MapPost("/submit", Submit);
        api.MapPut("/update", Update);
        api.MapPut("/retention", SaveRetention);
        api.MapDelete("/delete/{id}", Delete);
    }

    private static async Task<Ok<FeedbackAccess>> GetAccess([FromServices] IFeedbackManager manager)
        => TypedResults.Ok(await manager.GetAccess().ConfigureAwait(false));

    private static async Task<Ok<int>> CountExpiring([FromServices] IFeedbackManager manager, int months)
        => TypedResults.Ok(await manager.CountExpiring(new FeedbackRetention(months)).ConfigureAwait(false));

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Submit(
        [FromServices] IFeedbackManager manager,
        [FromBody] FeedbackSubmission submission)
    {
        if(!submission.IsComplete())
        {
            return TypedResults.Problem("The feedback is incomplete.", statusCode: StatusCodes.Status400BadRequest);
        }

        ErrorMessage? error = await manager.Submit(submission).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }

    private static async Task<Results<Ok, NotFound, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Update(
        [FromServices] IFeedbackManager manager,
        [FromBody] FeedbackUpdateRequest request)
    {
        if(!request.Id.IsInitialized())
        {
            return MissingId();
        }

        return ToResponse(await manager.Update(request.Id, request.State, request.Answer).ConfigureAwait(false));
    }

    private static async Task<Results<Ok, NotFound, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Delete(
        [FromServices] IFeedbackManager manager,
        EntityId id)
    {
        if(!id.IsInitialized())
        {
            return MissingId();
        }

        return ToResponse(await manager.Delete(id).ConfigureAwait(false));
    }

    private static async Task<Results<Ok, NotFound, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> SaveRetention(
        [FromServices] IFeedbackManager manager,
        [FromBody] FeedbackRetention retention)
        => ToResponse(await manager.SaveRetention(retention).ConfigureAwait(false));

    private static ProblemHttpResult MissingId() => TypedResults.Problem("The id is required.", statusCode: StatusCodes.Status400BadRequest);

    private static Results<Ok, NotFound, UnprocessableEntity<ErrorMessage>, ProblemHttpResult> ToResponse(FeedbackResult result)
        => result.Outcome switch
        {
            FeedbackOutcome.Done => TypedResults.Ok(),
            FeedbackOutcome.NotFound => TypedResults.NotFound(),
            FeedbackOutcome.Invalid => TypedResults.UnprocessableEntity(new ErrorMessage(Title, result.Reason ?? string.Empty)),
            _ => TypedResults.Problem("Feedback can only be changed on the PC of the server.", statusCode: StatusCodes.Status403Forbidden),
        };
}
