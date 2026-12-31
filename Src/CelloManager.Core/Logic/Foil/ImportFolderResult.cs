using ColloManager.Services.Logic.Foil.ImportFiles;

namespace CelloManager.Core.Logic.Foil;

/// <summary>
///     Either the content of a permitted folder or the reason for its rejection, which is meant for the log only.
/// </summary>
public sealed record ImportFolderResult(ImportFolderContent? Content, string? RejectionReason);
