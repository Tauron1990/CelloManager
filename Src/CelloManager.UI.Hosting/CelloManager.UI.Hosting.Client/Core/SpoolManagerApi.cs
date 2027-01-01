using System.Collections.Immutable;
using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class SpoolManagerApi(IEventApi eventApiConnection, ISpoolManagerApi spoolManagerApi) : ISpoolManager
{
    public IObservable<IChangeSet<ReadySpoolModel, EntityId>> CurrentSpools => eventApiConnection.CurrentSpools.Transform(data => new ReadySpoolModel(data, this));

    public IObservable<SpoolAmount> Count => eventApiConnection.SpoolAmount;

    public IObservable<IChangeSet<SpoolCategory, SpoolCategory>> KnowenCategorys => eventApiConnection.KnownCategorys;

    public Task<bool> ValidateName(ValidateNameRequest request) => spoolManagerApi.ValidateName(request);

    public Task<bool> ValidateModifyName(OldValidateNameRequest request) => spoolManagerApi.ValidateModifyName(request);

    public Task<bool> Exist(SpoolName name, SpoolCategory category) => spoolManagerApi.Exist(name, category);

    public Task<bool> CanDelete(EntityId spool) => spoolManagerApi.CanDelete(spool);

    public Task<bool> CreateSpool(SpoolName name, SpoolCategory category, SpoolAmount amount, SpoolAmount needAmount)
        => spoolManagerApi.CreateSpool(SpoolData.New(name, category, amount, needAmount));

    public Task<bool> UpdateSpool(SpoolData old, SpoolName? name, SpoolCategory? category, SpoolAmount amount, SpoolAmount needAmount)
        => spoolManagerApi.UpdateSpool(new UpdateSpoolRequest(old, name, category, amount, needAmount));

    public async Task<ExportResult> ExportToJson()
    {
        try
        {
            return await spoolManagerApi.ExportToJson().ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false)
                ?? new ErrorMessage("Export", e.Message);
        }
    }

    public Task<ErrorMessage?> ImportFromJson(string data) => RunImport(spoolManagerApi.ImportFromJson(data));

    public Task<ErrorMessage?> ImportFromLegacy(string data) => RunImport(spoolManagerApi.ImportFromLegacy(data));

    public Task<bool> Delete(EntityId spool) => spoolManagerApi.Delete(spool);

    public Task RunDecrement(SpoolData model) => spoolManagerApi.RunDecrement(model);

    public Task RunIncrement(SpoolData model) => spoolManagerApi.RunIncrement(model);

    public Task RunReturn(SpoolData model) => spoolManagerApi.RunReturn(model);

    public Task<bool> CorrectStock(ImmutableList<StockCorrection> corrections) => spoolManagerApi.CorrectStock(corrections);

    private static async Task<ErrorMessage?> RunImport(Task import)
    {
        try
        {
            await import.ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false);
        }
    }
}