namespace CelloManager.UI.ViewModels;

public sealed record OrderCategoryModel(string Name, IReadOnlyList<string> Positions);
