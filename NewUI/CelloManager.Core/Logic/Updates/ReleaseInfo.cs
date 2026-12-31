namespace CelloManager.Core.Logic.Updates;

/// <param name="Version">Version number with three parts.</param>
/// <param name="Notes">Changes as plain text.</param>
/// <param name="PublishedAt">Time of the publication.</param>
/// <param name="PageUrl">Page of the release.</param>
/// <param name="DownloadUrl">Address of the ZIP.</param>
/// <param name="Size">Size of the ZIP in bytes.</param>
/// <param name="Sha256">Checksum of the ZIP as hexadecimal text.</param>
/// <param name="StartScript">Number of the start script that the release needs; 0 if unknown.</param>
public sealed record ReleaseInfo(Version Version, string Notes, DateTimeOffset PublishedAt, Uri PageUrl, Uri DownloadUrl, long Size, string Sha256, int StartScript);
