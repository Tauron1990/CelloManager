using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.StockHistory;

/// <summary>A foil with recorded movements; it stays after the foil was deleted.</summary>
/// <param name="Consumption">Withdrawals less their reversals and returns; never below 0.</param>
/// <param name="LastMovement">The number of the latest movement, so that every booking changes this record.</param>
public sealed record StockHistoryFoil(EntityId Id, SpoolName Name, SpoolCategory Category, bool IsDeleted, int Consumption, long LastMovement) : IHasId;
