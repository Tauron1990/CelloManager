using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Reads the releases of the public repository. Only the general program name is sent.</summary>
public sealed partial class GitHubReleaseSource(HttpClient client, ServerPlatform platform) : IReleaseSource
{
    private const string Repository = "Tauron1990/CelloManager";
    private const string DigestPrefix = "sha256:";
    private const int MaximumNotesLength = 20_000;

    private static readonly TimeSpan QueryLimit = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan DataLimit = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public async Task<ReleaseInfo?> GetLatest(CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(QueryLimit);
        using HttpRequestMessage request = CreateRequest(new Uri($"https://api.github.com/repos/{Repository}/releases/latest"));
        request.Headers.Accept.ParseAdd("application/vnd.github+json");

        using HttpResponseMessage response = await client.SendAsync(request, limit.Token).ConfigureAwait(false);
        if(response.StatusCode == HttpStatusCode.NotFound) return null;

        response.EnsureSuccessStatusCode();
        GitHubRelease? release = await response.Content.ReadFromJsonAsync<GitHubRelease>(JsonOptions, limit.Token).ConfigureAwait(false);
        return release is null ? null : Convert(release);
    }

    public async Task Download(ReleaseInfo release, string file, Action<int> progress, CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(DataLimit);
        using HttpRequestMessage request = CreateRequest(release.DownloadUrl);
        using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        Stream input = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);
        await using (input.ConfigureAwait(false))
        {
            FileStream output = File.Create(file);
            await using (output.ConfigureAwait(false))
            {
                await Copy(input, output, release.Size, progress, limit).ConfigureAwait(false);
            }
        }
    }

    private static async Task Copy(Stream input, Stream output, long size, Action<int> progress, CancellationTokenSource limit)
    {
        byte[] buffer = new byte[81_920];
        long total = 0;
        int reported = 0;
        int count;
        while ((count = await input.ReadAsync(buffer, limit.Token).ConfigureAwait(false)) > 0)
        {
            limit.CancelAfter(DataLimit);
            total += count;
            if(total > size) throw new HttpRequestException("The download is larger than announced.");

            await output.WriteAsync(buffer.AsMemory(0, count), limit.Token).ConfigureAwait(false);
            int percentage = (int)(total * 100 / size);
            if(percentage == reported) continue;

            reported = percentage;
            progress(percentage);
        }

        if(total < size) throw new HttpRequestException("The download is smaller than announced.");
    }

    private static HttpRequestMessage CreateRequest(Uri address)
    {
        HttpRequestMessage request = new(HttpMethod.Get, address);
        request.Headers.UserAgent.ParseAdd("CelloManager");
        return request;
    }

    private ReleaseInfo? Convert(GitHubRelease release)
    {
        if(release.Draft || release.Prerelease || release.TagName is not ['v', .. string number] || !Installation.IsVersion(number)) return null;

        string name = $"CelloManager-{number}-{platform.Runtime}.zip";
        GitHubAsset? asset = release.Assets?.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.Ordinal));
        if(asset is not { State: "uploaded", Size: > 0, Digest: { } digest } || !DigestPattern().IsMatch(digest)) return null;

        // The addresses are built, so that an answer cannot redirect the download to another place.
        string releases = $"https://github.com/{Repository}/releases";
        string notes = release.Body ?? string.Empty;
        return new ReleaseInfo(
            Version.Parse(number),
            CleanNotes(notes),
            release.PublishedAt ?? DateTimeOffset.UnixEpoch,
            new Uri($"{releases}/tag/{release.TagName}"),
            new Uri($"{releases}/download/{release.TagName}/{name}"),
            asset.Size,
            digest[DigestPrefix.Length..],
            ReadScriptNumber(notes, asset.Label));
    }

    // Linux does not use the notes: installed Windows versions remove only their own marker and would show a second one to their users.
    private int ReadScriptNumber(string notes, string? label)
    {
        Match match = platform == ServerPlatform.Windows ? StartScriptPattern().Match(notes) : LabelPattern().Match(label ?? string.Empty);
        return match.Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
    }

    private static string CleanNotes(string notes)
    {
        string text = StartScriptPattern().Replace(notes, string.Empty).ReplaceLineEndings("\n").Trim();
        return text.Length <= MaximumNotesLength ? text : text[..MaximumNotesLength];
    }

    [GeneratedRegex(@"<!--\s*Startskript:\s*(\d{1,6})\s*-->", RegexOptions.None, 1000)]
    private static partial Regex StartScriptPattern();

    [GeneratedRegex(@"\(Startskript (\d{1,6})\)\s*\z", RegexOptions.None, 1000)]
    private static partial Regex LabelPattern();

    [GeneratedRegex(@"\Asha256:[0-9a-fA-F]{64}\z", RegexOptions.None, 1000)]
    private static partial Regex DigestPattern();

    private sealed record GitHubRelease(string? TagName, bool Draft, bool Prerelease, DateTimeOffset? PublishedAt, string? Body, GitHubAsset[]? Assets);

    private sealed record GitHubAsset(string? Name, string? Label, string? State, long Size, string? Digest);
}
