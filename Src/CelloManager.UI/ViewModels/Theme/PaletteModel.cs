namespace CelloManager.UI.ViewModels.Theme;

/// <param name="Id">Identifies the palette.</param>
/// <param name="Name">Name for the user.</param>
/// <param name="Color">Main color in the current brightness mode as a CSS value.</param>
public sealed record PaletteModel(string Id, string Name, string Color);
