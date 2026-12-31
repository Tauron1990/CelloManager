// ReSharper disable All

using CelloManager.Core.Logic.Updates;

namespace CelloManager.Core.Tests.Updates;

/// <summary>Provides a prepared release without a network and counts the requests.</summary>
internal sealed class FakeReleaseSource : IReleaseSource
{
    private int _requests;
    private int _downloads;

    public ReleaseInfo? Latest { get; set; }

    public byte[] Package { get; set; } = [];

    public Exception? RequestError { get; set; }

    public Exception? DownloadError { get; set; }

    public int Requests => Volatile.Read(ref _requests);

    public int Downloads => Volatile.Read(ref _downloads);

    public static ReleaseInfo Release(string version, int startScript = 1, long size = 1000, string sha256 = "00")
        => new(
            Version.Parse(version),
            "Neues in " + version,
            UpdateTestDirectory.Since,
            new Uri("https://github.com/Tauron1990/CelloManager/releases/tag/v" + version),
            new Uri("https://github.com/Tauron1990/CelloManager/releases/download/v" + version + "/x.zip"),
            size,
            sha256,
            startScript);

    public async Task<ReleaseInfo?> GetLatest(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requests);
        await Task.Yield();
        return RequestError is null ? Latest : throw RequestError;
    }

    public async Task Download(ReleaseInfo release, string file, Action<int> progress, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _downloads);
        await File.WriteAllBytesAsync(file, DownloadError is null ? Package : Package[..(Package.Length / 2)], cancellationToken);
        progress(50);
        if(DownloadError is not null) throw DownloadError;
        progress(100);
    }
}
