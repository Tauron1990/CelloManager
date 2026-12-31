namespace CelloManager.Core.Logic.Updates;

public interface IReleaseSource
{
    /// <summary>Returns the latest release, or null if there is none that can be installed. Throws if the request fails.</summary>
    Task<ReleaseInfo?> GetLatest(CancellationToken cancellationToken);

    /// <summary>Writes the ZIP to the file and reports the percentage. Throws if the download is interrupted or too large.</summary>
    Task Download(ReleaseInfo release, string file, Action<int> progress, CancellationToken cancellationToken);
}
