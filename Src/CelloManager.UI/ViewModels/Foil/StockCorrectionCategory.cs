namespace CelloManager.UI.ViewModels.Foil;

public sealed record StockCorrectionCategory(string Name, IReadOnlyList<StockCorrectionRowViewModel> Rows);
