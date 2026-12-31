using ColloManager.Services.Data;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>A foil that can be ordered. The value equality keeps the selection when the stock changes.</summary>
public sealed record FoilOption(SpoolName Name, SpoolCategory Category)
{
    public string Label => $"{Category.Value} {Name.Value}";
}
