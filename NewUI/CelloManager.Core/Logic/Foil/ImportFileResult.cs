namespace CelloManager.Core.Logic.Foil;

/// <summary>
///     Either the full path of a permitted import file or the reason for its rejection, which is meant for the log
///     only.
/// </summary>
public sealed record ImportFileResult(string? FullPath, string? RejectionReason);