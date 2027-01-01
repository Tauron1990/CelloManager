using System.Globalization;
using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class StockHistoryManagerApi(IEventApi events, IStockHistoryManagerApi api) : IStockHistoryManager
{
    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => events.StockHistoryFoils;

    public IObservable<UndoSettings> Settings => events.UndoSettings;

    public Task<StockMovementPage> GetMovements(StockMovementQuery query)
        => api.GetMovements(query.Foil?.Value.ToString("D", CultureInfo.InvariantCulture), query.Group?.ToString(), query.Before, query.From);

    public async Task<ErrorMessage?> SaveSettings(UndoSettings settings)
    {
        try
        {
            await api.SaveSettings(settings).ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("Rücknahme von Buchungen", e.Message);
        }
    }
}
