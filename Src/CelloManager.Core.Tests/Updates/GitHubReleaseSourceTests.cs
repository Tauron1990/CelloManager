// ReSharper disable All

using System.Net;
using System.Text;
using System.Text.Json;
using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class GitHubReleaseSourceTests
{
    private const string Hash = "4a647000685444d0ac6093c91e36f7ef7ca4f1ba0ea2de58ad3163838477164c";
    private const string Zip = "https://github.com/Tauron1990/CelloManager/releases/download/v2.10.0/CelloManager-2.10.0-win-x64.zip";

    [Fact]
    public async Task LatestReleaseIsReadFromTheRepository()
    {
        FakeHandler handler = new(_ => Json(Release()));

        ReleaseInfo? release = await Get(handler);

        Assert.NotNull(release);
        Assert.Equal(new Version(2, 10, 0), release.Version);
        Assert.Equal("### Neu\n\n- <b>Größe</b>", release.Notes);
        Assert.Equal(new DateTimeOffset(2026, 12, 30, 23, 48, 3, TimeSpan.Zero), release.PublishedAt);
        Assert.Equal("https://github.com/Tauron1990/CelloManager/releases/tag/v2.10.0", release.PageUrl.AbsoluteUri);
        Assert.Equal(Zip, release.DownloadUrl.AbsoluteUri);
        Assert.Equal(94746805, release.Size);
        Assert.Equal(Hash, release.Sha256, ignoreCase: true);
        Assert.Equal(3, release.StartScript);
        Assert.Equal("https://api.github.com/repos/Tauron1990/CelloManager/releases/latest", Assert.Single(handler.Requests).Address);
    }

    [Fact]
    public async Task OnlyTheGeneralProgramNameIsSent()
    {
        FakeHandler handler = new(_ => Json(Release()));

        await Get(handler);

        (_, HttpMethod method, string agent, bool hasBody) = Assert.Single(handler.Requests);
        Assert.Equal((HttpMethod.Get, "CelloManager", false), (method, agent, hasBody));
    }

    [Theory]
    [InlineData("no marker", 0)]
    [InlineData("text\r\n\r\n<!-- Startskript: 12 -->\r\n", 12)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    public async Task StartScriptComesFromTheMarkerInTheNotes(string? body, int expected)
    {
        ReleaseInfo? release = await Get(new FakeHandler(_ => Json(Release(body: body))));

        Assert.Equal(expected, release?.StartScript);
        Assert.DoesNotContain("<!--", release?.Notes, StringComparison.Ordinal);
    }

    // The addresses are built from the version; an answer cannot redirect the download to another place.
    [Fact]
    public async Task ForeignAddressesInTheAnswerAreIgnored()
    {
        string json = Release().Replace("https://github.com/Tauron1990", "http://evil.example/other", StringComparison.Ordinal);

        ReleaseInfo? release = await Get(new FakeHandler(_ => Json(json)));

        Assert.Equal(Zip, release?.DownloadUrl.AbsoluteUri);
        Assert.StartsWith("https://github.com/Tauron1990/CelloManager/", release?.PageUrl.AbsoluteUri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("draft")]
    [InlineData("prerelease")]
    [InlineData("tag v2.10")]
    [InlineData("tag v2.10.0-beta")]
    [InlineData("tag v2.10.0/../..")]
    [InlineData("tag Release")]
    [InlineData("asset CelloManager-2.9.0-win-x64.zip")]
    [InlineData("asset CelloManager-2.10.0-win-arm64.zip")]
    [InlineData("digest null")]
    [InlineData("digest sha512:4a64")]
    [InlineData("digest sha256:4a64")]
    [InlineData("state starter")]
    public async Task UnusableReleaseIsNotOffered(string defect)
    {
        string[] parts = defect.Split(' ');
        string json = parts[0] switch
        {
            "draft" => Release(draft: true),
            "prerelease" => Release(prerelease: true),
            "tag" => Release(tag: parts[1]),
            "asset" => Release(asset: parts[1]),
            "digest" => Release(digest: parts[1] == "null" ? null : parts[1]),
            _ => Release(state: parts[1]),
        };

        Assert.Null(await Get(new FakeHandler(_ => Json(json))));
    }

    [Fact]
    public async Task RepositoryWithoutReleasesOffersNothing()
        => Assert.Null(await Get(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound))));

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task FailedRequestIsReported(HttpStatusCode status)
        => await Assert.ThrowsAsync<HttpRequestException>(() => Get(new FakeHandler(_ => new HttpResponseMessage(status))));

    [Fact]
    public async Task DownloadWritesTheFileAndReportsRisingPercentages()
    {
        byte[] content = [.. Enumerable.Range(0, 1_000_000).Select(number => (byte)number)];
        using UpdateTestDirectory directory = new();
        string file = Path.Combine(directory.Root, "paket.zip");
        List<int> progress = [];

        await Download(new FakeHandler(_ => Bytes(content)), content.Length, file, progress.Add);

        Assert.Equal(content, await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken));
        Assert.Equal(progress.Distinct().Order(), progress);
        Assert.Equal(100, progress[^1]);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1500)]
    public async Task DownloadWithAnotherSizeFails(int size)
    {
        using UpdateTestDirectory directory = new();

        await Assert.ThrowsAnyAsync<Exception>(() => Download(new FakeHandler(_ => Bytes(new byte[size])), 1000, Path.Combine(directory.Root, "paket.zip"), _ => { }));
    }

    private static async Task<ReleaseInfo?> Get(FakeHandler handler)
    {
        using HttpClient client = new(handler);
        return await new GitHubReleaseSource(client, ServerPlatform.Windows).GetLatest(TestContext.Current.CancellationToken);
    }

    private static async Task Download(FakeHandler handler, long size, string file, Action<int> progress)
    {
        ReleaseInfo release = new(new Version(2, 10, 0), "", DateTimeOffset.UnixEpoch, new Uri(Zip), new Uri(Zip), size, Hash, 0);
        using HttpClient client = new(handler);
        await new GitHubReleaseSource(client, ServerPlatform.Windows).Download(release, file, progress, TestContext.Current.CancellationToken);
        Assert.Equal(Zip, Assert.Single(handler.Requests).Address);
    }

    private static string Release(
        string tag = "v2.10.0",
        bool draft = false,
        bool prerelease = false,
        string asset = "CelloManager-2.10.0-win-x64.zip",
        string? digest = "sha256:" + Hash,
        string state = "uploaded",
        string? body = "### Neu\r\n\r\n- <b>Größe</b>\r\n\r\n<!-- Startskript: 3 -->")
        => JsonSerializer.Serialize(
            new
            {
                html_url = "https://github.com/Tauron1990/CelloManager/releases/tag/" + tag,
                tag_name = tag,
                draft,
                prerelease,
                published_at = "2026-12-30T23:48:03Z",
                body,
                assets = new object[]
                         {
                             new { name = "Quelltext.zip", state = "uploaded", size = 5, digest = "sha256:" + new string('0', 64), browser_download_url = "https://github.com/Tauron1990/a.zip" },
                             new { name = asset, state, size = 94746805, digest, browser_download_url = "https://github.com/Tauron1990/CelloManager/releases/download/" + tag + "/" + asset },
                         },
            });

    private static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage Bytes(byte[] content) => new(HttpStatusCode.OK) { Content = new StreamContent(new MemoryStream(content)) };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<(string Address, HttpMethod Method, string Agent, bool HasBody)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.AbsoluteUri, request.Method, request.Headers.UserAgent.ToString(), request.Content is not null));
            return Task.FromResult(answer(request));
        }
    }
}
