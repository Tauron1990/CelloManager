using System.Collections.Immutable;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface ISpoolManagerApi
{
    [Post("/validate")]
    Task<bool> ValidateName([Body] ValidateNameRequest request);

    [Post("/validate-modify")]
    Task<bool> ValidateModifyName([Body] OldValidateNameRequest request);

    [Get("/exist")]
    Task<bool> Exist([Query("name")] SpoolName name, [Query("category")] SpoolCategory category);

    [Get("/can-delete/{spool}")]
    Task<bool> CanDelete(EntityId spool);

    [Post("/create")]
    Task<bool> CreateSpool([Body] SpoolData data);

    [Patch("/update")]
    Task<bool> UpdateSpool([Body] UpdateSpoolRequest request);

    [Get("/export")]
    Task<ExportResult> ExportToJson();

    [Post("/import")]
    Task ImportFromJson([Body] string data);

    [Post("/legacy-import")]
    Task ImportFromLegacy([Body] string data);

    [Delete("/delete/{spool}")]
    Task<bool> Delete(EntityId spool);

    [Post("/decrement")]
    Task RunDecrement([Body] SpoolData model);

    [Post("/increment")]
    Task RunIncrement([Body] SpoolData model);

    [Post("/return")]
    Task RunReturn([Body] SpoolData model);

    [Post("/correct")]
    Task<bool> CorrectStock([Body] ImmutableList<StockCorrection> corrections);
}