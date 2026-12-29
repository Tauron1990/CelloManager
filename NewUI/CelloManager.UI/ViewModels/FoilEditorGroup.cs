using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.UI.ViewModels;

public sealed record FoilEditorGroup(string Name, IReadOnlyList<ReadySpoolModel> Foils);
