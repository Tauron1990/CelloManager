using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using DynamicData;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Reads the recorded movements and stores how long a booking can be taken back.</summary>
public sealed class StockHistoryManager(SpoolRepository repository, OptionsRepository options, ILogger<StockHistoryManager> logger) : IStockHistoryManager
{
    public IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils => throw new NotImplementedException();

    public IObservable<UndoSettings> Settings => throw new NotImplementedException();

    public Task<StockMovementPage> GetMovements(StockMovementQuery query) => throw new NotImplementedException();

    public Task<ErrorMessage?> SaveSettings(UndoSettings settings) => throw new NotImplementedException();
}
