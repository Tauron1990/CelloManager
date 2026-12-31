// ReSharper disable All

using CelloManager.Core.Logic.Updates;

namespace CelloManager.UI.Hosting.Tests;

/// <summary>Replaces GitHub in all host tests.</summary>
internal sealed class FakeReleaseSource(ReleaseInfo? latest = null) : IReleaseSource
{
    private int _requests;

    public int Requests => Volatile.Read(ref _requests);

    public static ReleaseInfo Release(string version)
        => new(
            Version.Parse(version),
            "Neues in " + version,
            DateTimeOffset.UnixEpoch,
            new Uri("https://github.com/Tauron1990/CelloManager/releases/tag/v" + version),
            new Uri("https://github.com/Tauron1990/CelloManager/releases/download/v" + version + "/x.zip"),
            1000,
            "00",
            1);

    public Task<ReleaseInfo?> GetLatest(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requests);
        return Task.FromResult(latest);
    }

    public Task Download(ReleaseInfo release, string file, Action<int> progress, CancellationToken cancellationToken)
        => throw new NotSupportedException("Host tests must not install anything.");
}
