using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;

namespace ColloManager.Services.Logic.Foil.StockHistory;

public interface IStockHistoryManager
{
    /// <summary>All foils with movements. Every movement and every new name changes an entry, so this also announces new movements.</summary>
    IObservable<IChangeSet<StockHistoryFoil, EntityId>> Foils { get; }

    /// <summary>The current time for taking bookings back, or the default one while nothing valid is stored.</summary>
    IObservable<UndoSettings> Settings { get; }

    /// <summary>Checks and stores the setting. Returns the reason if it is invalid; the stored setting stays unchanged then.</summary>
    Task<ErrorMessage?> SaveSettings(UndoSettings settings);

    Task<StockMovementPage> GetMovements(StockMovementQuery query);
}
