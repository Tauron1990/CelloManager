using ColloManager.Services.Data;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>The rules for the name and category of a foil that a user enters.</summary>
internal static class FoilInput
{
    public static string? GetNameError(string? name)
        => string.IsNullOrEmpty(name) || SpoolName.TryFrom(name, out _) ? null : "Der Name muss mit einer Zahl beginnen.";

    public static string? GetCategoryError(string? category)
        => string.IsNullOrEmpty(category) || SpoolCategory.TryFrom(category, out _) ? null : "Die Kategorie muss Buchstaben oder Ziffern enthalten.";
}
