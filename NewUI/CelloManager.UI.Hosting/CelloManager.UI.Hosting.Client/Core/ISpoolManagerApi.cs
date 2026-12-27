using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface ISpoolManagerApi
{
    [Post("/validate")]
    Task<bool> ValidateName([Body]ValidateNameRequest request);
    
    [Post("/validateModify")]
    Task<bool> ValidateModifyName([Body]OldValidateNameRequest request);
    
    [Get("/exist")]
    Task<bool> Exist([Query("name")]SpoolName name, [Query("category")]SpoolCategory category);
    
    [Get("/canDelete/{spool}")]
    Task<bool> CanDelete(EntityId spool);
    
    [Post("/create")]
    Task<bool> CreateSpool([Body]SpoolData data);
    
    [Post("/update")]
    Task<bool> UpdateSpool([Body]UpdateSpoolRequest request);
    
    [Get("/export")]
    Task<ExportResult> ExportToJson();
    
    [Post("/import")]
    Task<ErrorMessage?> ImportFromJson([Body]string data);

    [Post("/legacyImport")]
    Task<ErrorMessage?> ImportFromLegacy([Body]string data);
    
    [Post("/delete")]
    Task<bool> Delete([Body]SpoolData model);

    [Post("/decrement")]
    Task RunDecrement([Body]SpoolData model);

    [Post("/increment")]
    Task RunIncrement([Body]SpoolData model);
}