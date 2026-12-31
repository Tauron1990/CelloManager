namespace CelloManager.Core.Logic.Updates;

/// <summary>Reads the releases of the public repository. Only the general program name is sent.</summary>
public sealed class GitHubReleaseSource(HttpClient client) : IReleaseSource
{
    public Task<ReleaseInfo?> GetLatest(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task Download(ReleaseInfo release, string file, Action<int> progress, CancellationToken cancellationToken) => throw new NotImplementedException();
}
