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
            "/api/spoolmanager",
            builder =>
            {
                builder.UseRouting();
                builder.UseEndpoints(
                    api =>
                    {
                        api.MapGet("/exist", Exist);
                        api.MapGet("/canDelete/{spool}", CanDelete);
                        api.MapGet("/export", ExportToJson);

                        api.MapPost("/validate", ValidateName);
                        api.MapPost("/validateModify", ValidateModifyName);
                        api.MapPost("/create", CreateSpool);
                        api.MapPost("/update", UpdateSpool);
                        api.MapPost("/import", ImportFromJson);
                        api.MapPost("/legacyImport", ImportFromLegacy);
                        api.MapPost("/delete", Delete);
                        api.MapPost("/decrement", RunDecrement);
                        api.MapPost("/increment", RunIncrement);
                    });
            });
    }

    private static async Task<bool> ValidateName([FromServices]ISpoolManager manager, [FromBody]ValidateNameRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        return await manager.ValidateName(request).ConfigureAwait(false);
    }
    
    private static async Task<Results<Ok<bool>, ProblemHttpResult>> ValidateModifyName([FromServices]ISpoolManager manager, [FromBody]OldValidateNameRequest request)
    {
        if (!IsComplete(request.Old))
        {
            return TypedResults.Problem("A complete old spool is required.", statusCode: StatusCodes.Status400BadRequest);
        }
        
        return TypedResults.Ok(await manager.ValidateModifyName(request).ConfigureAwait(false));
    }
    
    private static async Task<bool> Exist([FromServices]ISpoolManager manager, [FromQuery]SpoolName name, [FromQuery]SpoolCategory category)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(category);
        
        return await manager.Exist(name, category).ConfigureAwait(false);
    }
    
    private static async Task<bool> CanDelete([FromServices]ISpoolManager manager, [FromRoute]EntityId spool) 
        => await manager.CanDelete(spool).ConfigureAwait(false);
    
    private static async Task<bool> CreateSpool([FromServices]ISpoolManager manager, [FromBody]SpoolData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        
        return await manager.CreateSpool(data.Name, data.Category, data.Amount, data.NeedAmount).ConfigureAwait(false);
    }

    private static async Task<Results<Ok<bool>, ProblemHttpResult>> UpdateSpool([FromServices] ISpoolManager manager, [FromBody] UpdateSpoolRequest request)
    {
        if (!IsComplete(request.OldData) || !request.Amount.IsInitialized() || !request.NeedAmount.IsInitialized())
        {
            return TypedResults.Problem("A complete old spool, amount and needAmount are required.", statusCode: StatusCodes.Status400BadRequest);
        }
        
        bool updated = await manager.UpdateSpool(request.OldData, request.Name, request.Category, request.Amount, request.NeedAmount).ConfigureAwait(false);
        return TypedResults.Ok(updated);
    }

    // Properties missing in the JSON leave the value objects uninitialized, which would throw on first access.
    private static bool IsComplete(SpoolData? spool)
        => spool is { Name: not null, Category: not null }
        && spool.Id.IsInitialized()
        && spool.Amount.IsInitialized()
        && spool.NeedAmount.IsInitialized();

    private static async Task<ExportResult> ExportToJson([FromServices] ISpoolManager manager)
    {
        return await manager.ExportToJson().ConfigureAwait(false);
    }

    private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>>> ImportFromJson(
        [FromServices] ISpoolManager manager,
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        using StreamReader reader = new(request.Body);
        string data = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(data))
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

        if (string.IsNullOrWhiteSpace(data))
        {
            return ToResult(new ErrorMessage("Api", "Data is null or whitespace"));
        }

        ErrorMessage? error = await manager.ImportFromLegacy(data).ConfigureAwait(false);
        return ToResult(error);
    }

    private static Results<Ok, UnprocessableEntity<ErrorMessage>> ToResult(ErrorMessage? error)
        => error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);

    private static async Task<bool> Delete([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        ArgumentNullException.ThrowIfNull(model);
        
        return await manager.Delete(model).ConfigureAwait(false);
    }

    private static async Task RunDecrement([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        ArgumentNullException.ThrowIfNull(model);
        
        await manager.RunDecrement(model).ConfigureAwait(false);
    }

    private static async Task RunIncrement([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        ArgumentNullException.ThrowIfNull(model);

        await manager.RunIncrement(model).ConfigureAwait(false);
    }
}