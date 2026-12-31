using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.SpoolManager;

/// <summary>Content of an export file.</summary>
public sealed record InventoryData(SpoolData[] Spools, PriceDefinition[] Prices);
