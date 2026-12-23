using System.Reactive;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Mvc;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Services;

public static class SpoolManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/spoolmanager",
            builder =>
            {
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
    
    private static async Task<bool> ValidateModifyName([FromServices]ISpoolManager manager, [FromBody]OldValidateNameRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        return await manager.ValidateModifyName(request).ConfigureAwait(false);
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

    private static async Task<bool> UpdateSpool([FromServices] ISpoolManager manager, [FromBody] UpdateSpoolRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        return await manager.UpdateSpool(request.OldData, request.Name, request.Category, request.Amount, request.NeedAmount).ConfigureAwait(false);
    }
    
    private static async Task<ExportResult> ExportToJson([FromServices] ISpoolManager manager)
    {
        return await manager.ExportToJson().ConfigureAwait(false);
    }

    private static async Task<ErrorMessage?> ImportFromJson([FromServices] ISpoolManager manager, [FromBody] string data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data);
        
        return await manager.ImportFromJson(data).ConfigureAwait(false);
    }

    private static async Task<ErrorMessage?> ImportFromLegacy([FromServices] ISpoolManager manager, [FromBody] string data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data);
        
        return await manager.ImportFromLegacy(data).ConfigureAwait(false);
    }

    private static async Task<bool> Delete([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        ArgumentNullException.ThrowIfNull(model);
        
        return await manager.Delete(model).ConfigureAwait(false);
    }

    private static async Task<Unit> RunDecrement([FromServices] ISpoolManager manager, [FromBody] SpoolData model)
    {
        ArgumentNullException.ThrowIfNull(model);
        
        return await manager.RunDecrement(model).ConfigureAwait(false);
    }

    private static async Task<Unit> RunIncrement([FromServices] ISpoolManager manager, [Body] SpoolData model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return await manager.RunIncrement(model).ConfigureAwait(false);
    }
}