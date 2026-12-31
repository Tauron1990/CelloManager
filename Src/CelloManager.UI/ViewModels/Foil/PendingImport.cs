namespace CelloManager.UI.ViewModels.Foil;

/// <summary>An import that waits for the confirmation of the user.</summary>
/// <param name="Source">Description of the source for the user.</param>
/// <param name="Data">JSON text, or the path of a file on the server.</param>
/// <param name="IsLegacy">The path leads to a database of an old version.</param>
internal sealed record PendingImport(string Source, string Data, bool IsLegacy = false);
