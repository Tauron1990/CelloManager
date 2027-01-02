using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class JobManagerApi
{
    private const string Title = "Auftrag";

    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/job-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(MapEndpoints);
            });
    }

    private static void MapEndpoints(IEndpointRouteBuilder api)
    {
        api.MapPost("/create", Create);
        api.MapPut("/update", Update);
        api.MapPut("/complete/{job}/{part}", CompletePart);
        api.MapPut("/reopen/{job}/{part}", ReopenPart);
        api.MapDelete("/delete/{job}", Delete);
        api.MapGet("/completed/{count:int}", GetCompleted);
        api.MapGet("/expiring/{months:int}", CountExpiring);
        api.MapPut("/retention", SaveRetention);
        api.MapPut("/finishing", SaveFinishing);
        api.MapPut("/consumption", SaveConsumption);
    }

    private static async Task<Results<Ok<JobResult>, NotFound, UnprocessableEntity<ErrorMessage>, Conflict<JobResult>, ProblemHttpResult>> Create(
        [FromServices] IJobManager manager,
        [FromBody] SaveJobRequest request)
        => request.IsComplete() ? ToResponse(await manager.Create(request).ConfigureAwait(false)) : Incomplete();

    private static async Task<Results<Ok<JobResult>, NotFound, UnprocessableEntity<ErrorMessage>, Conflict<JobResult>, ProblemHttpResult>> Update(
        [FromServices] IJobManager manager,
        [FromBody] SaveJobRequest request)
        => request.IsComplete() ? ToResponse(await manager.Update(request).ConfigureAwait(false)) : Incomplete();

    private static async Task<Results<Ok<JobResult>, NotFound, UnprocessableEntity<ErrorMessage>, Conflict<JobResult>, ProblemHttpResult>> CompletePart(
        [FromServices] IJobManager manager,
        EntityId job,
        EntityId part)
        => job.IsInitialized() && part.IsInitialized() ? ToResponse(await manager.CompletePart(job, part).ConfigureAwait(false)) : MissingId();

    private static async Task<Results<Ok<JobResult>, NotFound, UnprocessableEntity<ErrorMessage>, Conflict<JobResult>, ProblemHttpResult>> ReopenPart(
        [FromServices] IJobManager manager,
        EntityId job,
        EntityId part)
        => job.IsInitialized() && part.IsInitialized() ? ToResponse(await manager.ReopenPart(job, part).ConfigureAwait(false)) : MissingId();

    private static async Task<Results<Ok, NotFound, ProblemHttpResult>> Delete(
        [FromServices] IJobManager manager,
        EntityId job)
    {
        if(!job.IsInitialized())
        {
            return MissingId();
        }

        return await manager.Delete(job).ConfigureAwait(false) ? TypedResults.Ok() : TypedResults.NotFound();
    }

    private static async Task<Ok<CompletedJobs>> GetCompleted([FromServices] IJobManager manager, int count)
        => TypedResults.Ok(await manager.GetCompleted(count).ConfigureAwait(false));

    private static async Task<Ok<int>> CountExpiring([FromServices] IJobManager manager, int months)
        => TypedResults.Ok(await manager.CountExpiring(new JobRetention(months)).ConfigureAwait(false));

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> SaveRetention(
        [FromServices] IJobManager manager,
        [FromBody] JobRetention retention)
    {
        ErrorMessage? error = await manager.SaveRetention(retention).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> SaveFinishing(
        [FromServices] IJobManager manager,
        [FromBody] FinishingList list)
    {
        if(!list.IsComplete())
        {
            return TypedResults.Problem("The list is incomplete.", statusCode: StatusCodes.Status400BadRequest);
        }

        ErrorMessage? error = await manager.SaveFinishing(list).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> SaveConsumption(
        [FromServices] IJobManager manager,
        [FromBody] ConsumptionSettings settings)
    {
        ErrorMessage? error = await manager.SaveConsumption(settings).ConfigureAwait(false);
        return error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
    }

    private static ProblemHttpResult Incomplete() => TypedResults.Problem("The job is incomplete.", statusCode: StatusCodes.Status400BadRequest);

    private static ProblemHttpResult MissingId() => TypedResults.Problem("The ids are required.", statusCode: StatusCodes.Status400BadRequest);

    private static Results<Ok<JobResult>, NotFound, UnprocessableEntity<ErrorMessage>, Conflict<JobResult>, ProblemHttpResult> ToResponse(JobResult result)
        => result.Outcome switch
        {
            JobOutcome.Done => TypedResults.Ok(result),
            JobOutcome.NotFound => TypedResults.NotFound(),
            JobOutcome.Invalid => TypedResults.UnprocessableEntity(new ErrorMessage(Title, result.Reason ?? string.Empty)),
            _ => TypedResults.Conflict(result),
        };
}
