using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class StockHistoryManagerApi(IEventApi events, IStockHistoryManagerApi api) : IStockHistoryManager
{
    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => throw new NotImplementedException();

    public IObservable<UndoSettings> Settings => throw new NotImplementedException();

    public Task<StockMovementPage> GetMovements(StockMovementQuery query) => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveSettings(UndoSettings settings) => throw new NotImplementedException();
}
