namespace ColloManager.Services.Logic.Updates;

/// <param name="Version">Version number, for example 2.3.0.</param>
/// <param name="Notes">Changes as plain text; must never be rendered as HTML.</param>
/// <param name="PublishedAt">Time of the publication in UTC.</param>
/// <param name="PageUrl">Page with the download for the installation by hand.</param>
public sealed record UpdateRelease(string Version, string Notes, DateTimeOffset PublishedAt, string PageUrl);
