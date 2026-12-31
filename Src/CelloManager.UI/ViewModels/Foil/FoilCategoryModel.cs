namespace CelloManager.UI.ViewModels.Foil;

public sealed record FoilCategoryModel(string Name, IReadOnlyList<FoilViewModel> Foils);