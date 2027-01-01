using ColloManager.Services.Logic.Foil.StockHistory;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IStockHistoryManagerApi
{
    /// <summary>A missing value is left out of the address.</summary>
    [Get("/movements")]
    Task<StockMovementPage> GetMovements([Query("foil")] string? foil, [Query("group")] string? group, [Query("before")] long? before, [Query("from")] long? from);

    [Put("/settings")]
    Task SaveSettings([Body] UndoSettings settings);
}
