namespace CelloManager.UI.ViewModels;

public sealed record FoilCategoryModel(string Name, IReadOnlyList<FoilViewModel> Foils);
