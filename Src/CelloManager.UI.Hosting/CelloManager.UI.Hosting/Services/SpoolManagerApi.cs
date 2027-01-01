using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class SpoolManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/spool-manager",
            builder =>
            {
                builder.UseRouting();
                builder.UseEndpoints(
                    api =>
                    {
                        api.MapGet("/exist", Exist);
                        api.MapGet("/can-delete/{spool}", CanDelete);
                        api.MapGet("/export", ExportToJson);

                        api.MapPost("/validate", ValidateName);
                        api.MapPost("/validate-modify", ValidateModifyName);
                        api.MapPost("/create", CreateSpool);
                        // Not PUT: the update books the difference of the amount, so repeating it changes the result.
                        api.MapPatch("/update", UpdateSpool);
                        api.MapPost("/import", ImportFromJson);
                        api.MapPost("/legacy-import", ImportFromLegacy);
                        api.MapDelete("/delete/{spool}", Delete);
                        api.MapPost("/decrement", RunDecrement);
                        api.MapPost("/increment", RunIncrement);
                        api.MapPost("/return", RunReturn);
                        api.MapPost("/correct", CorrectStock);
                    });
            });
    }

    private static async Task<bool> ValidateName([FromServices] ISpoolManager manager, [FromBody] ValidateNameRequest request)
        => await manager.ValidateName(request).ConfigureAwait(false);

    private static async Task<Results<Ok<bool>, ProblemHttpResult>> ValidateModifyName([FromServices] ISpoolManager manager, [FromBody] OldValidateNameRequest request)
    {
        if(!IsComplete(request.Old))
        {
            return TypedResults.Problem("A complete old spool is required.", statusCode: StatusCodes.Status400BadRequest);
        }

        return TypedResults.Ok(await manager.ValidateModifyName(request).ConfigureAwait(false));
    }

    private static async Task<bool> Exist([FromServices] ISpoolManager manager, [FromQuery] SpoolName name, [FromQuery] SpoolCategory category)
        => await manager.Exist(name, category).ConfigureAwait(false);

    private static async Task<bool> CanDelete([FromServices] ISpoolManager manager, [FromRoute] EntityId spool)
        => await manager.CanDelete(spool).ConfigureAwait(false);

    // The id is optional, because the manager derives it.
    private static async Task<Results<Ok<bool>, ProblemHttpResult>> CreateSpool([FromServices] ISpoolManager manager, [FromBody] SpoolData data)
    {
        if(!HasContent(data))
        {
            return TypedResults.Problem("Name, category, amount and needAmount are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        bool created = await manager.CreateSpool(data.Name, data.Category, data.Amount, data.NeedAmount).ConfigureAwait(false);
        return TypedResults.Ok(created);
    }

    private static async Task<Results<Ok<bool>, ProblemHttpResult>> UpdateSpool([FromServices] ISpoolManager manager, [FromBody] UpdateSpoolRequest request)
    {
        if(!IsComplete(request.OldData) || !request.Amount.IsInitialized() || !request.NeedAmount.IsInitialized())
        {
            return TypedResults.Problem("A complete old spool, amount and needAmount are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        bool updated = await manager.UpdateSpool(request.OldData, request.Name, request.Category, request.Amount, request.NeedAmount).ConfigureAwait(false);
        return TypedResults.Ok(updated);
    }

    // Properties missing in the JSON leave the value objects uninitialized, which would throw on first access.
    private static bool IsComplete([NotNullWhen(true)] SpoolData? spool)
        => HasContent(spool) && spool.Id.IsInitialized();

    private static bool HasContent([NotNullWhen(true)] SpoolData? spool)
        => spool is { Name: not null, Category: not null }
        && spool.Amount.IsInitialized()
        && spool.NeedAmount.IsInitialized();

    private static async Task<Results<Ok<ExportResult>, UnprocessableEntity<ErrorMessage>>> ExportToJson([FromServices] ISpoolManager manager)
    {
        ExportResult result = await manager.ExportToJson().ConfigureAwait(false);
        return result is ErrorMessage error ? TypedResults.UnprocessableEntity(error) : TypedResults.Ok(result);
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> ImportFromJson(
        [FromServices] ISpoolManager manager,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        using StreamReader reader = new(request.Body);
        string data = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

        if(string.IsNullOrWhiteSpace(data))
        {
            return ToResult(new ErrorMessage("Api", "Data is null or whitespace"));
        }

        ErrorMessage? error = await manager.ImportFromJson(data).ConfigureAwait(false);
        return ToResult(error);
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> ImportFromLegacy(
        [FromServices] ISpoolManager manager,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        using StreamReader reader = new(request.Body);
        string data = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

        if(string.IsNullOrWhiteSpace(data))
        {
            return ToResult(new ErrorMessage("Api", "Data is null or whitespace"));
        }

        ErrorMessage? error = await manager.ImportFromLegacy(data).ConfigureAwait(false);
        return ToResult(error);
    }

    private static Results<Ok, UnprocessableEntity<ErrorMessage>> ToResult(ErrorMessage? error)
        => error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);

    private static async Task<bool> Delete([FromServices] ISpoolManager manager, [FromRoute] EntityId spool)
        => await manager.Delete(spool).ConfigureAwait(false);

    private static async Task<Results<Ok, ProblemHttpResult>> RunDecrement([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        if(!IsComplete(model))
        {
            return IncompleteSpool();
        }

        await manager.RunDecrement(model).ConfigureAwait(false);
        return TypedResults.Ok();
    }

    private static async Task<Results<Ok, ProblemHttpResult>> RunIncrement([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        if(!IsComplete(model))
        {
            return IncompleteSpool();
        }

        await manager.RunIncrement(model).ConfigureAwait(false);
        return TypedResults.Ok();
    }

    private static async Task<Results<Ok, ProblemHttpResult>> RunReturn([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        if(!IsComplete(model))
        {
            return IncompleteSpool();
        }

        await manager.RunReturn(model).ConfigureAwait(false);
        return TypedResults.Ok();
    }

    private static async Task<Results<Ok<bool>, ProblemHttpResult>> CorrectStock([FromServices] ISpoolManager manager, [FromBody] ImmutableList<StockCorrection> corrections)
    {
        if(!StockCorrection.AreValid(corrections))
        {
            return TypedResults.Problem("The corrections are invalid.", statusCode: StatusCodes.Status400BadRequest);
        }

        return TypedResults.Ok(await manager.CorrectStock(corrections).ConfigureAwait(false));
    }

    private static ProblemHttpResult IncompleteSpool()
        => TypedResults.Problem("A complete spool is required.", statusCode: StatusCodes.Status400BadRequest);
}