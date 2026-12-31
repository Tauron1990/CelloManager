// ReSharper disable All

using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CelloManager.Core.Logic.Updates;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

/// <summary>A release with one ZIP per system, as New-Release.ps1 creates it.</summary>
public sealed class ReleaseForLinuxTests
{
    private const string WindowsZip = "CelloManager-3.1.0-win-x64.zip";
    private const string LinuxZip = "CelloManager-3.1.0-linux-x64.zip";
    private const string Notes = "### Neu\n\n- Linux\n\n<!-- Startskript: 2 -->\n";

    [Fact]
    public async Task EverySystemFindsItsOwnPackageAndNumber()
    {
        ReleaseInfo? windows = await Get(ServerPlatform.Windows, WindowsZip, LinuxZip);
        ReleaseInfo? linux = await Get(ServerPlatform.Linux, WindowsZip, LinuxZip);

        Assert.Equal(("https://github.com/Tauron1990/CelloManager/releases/download/v3.1.0/" + WindowsZip, 100L, new string('1', 64), 2), Describe(windows));
        Assert.Equal(("https://github.com/Tauron1990/CelloManager/releases/download/v3.1.0/" + LinuxZip, 200L, new string('2', 64), 5), Describe(linux));
        Assert.Equal("### Neu\n\n- Linux", windows!.Notes);
        Assert.Equal(windows.Notes, linux!.Notes);

        static (string, long, string, int) Describe(ReleaseInfo? release) => (release!.DownloadUrl.AbsoluteUri, release.Size, release.Sha256, release.StartScript);
    }

    [Fact]
    public async Task PackageOfTheOtherSystemIsNotOffered()
    {
        Assert.Null(await Get(ServerPlatform.Linux, WindowsZip));
        Assert.Null(await Get(ServerPlatform.Windows, LinuxZip));
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("CelloManager-3.1.0-linux-x64.zip", 0)]
    [InlineData("CelloManager-3.1.0-linux-x64.zip (Startskript 12)", 12)]
    [InlineData("CelloManager (Startskript 12) und mehr", 0)]
    [InlineData("CelloManager (Startskript 99999999999)", 0)]
    public async Task NumberForLinuxComesFromTheLabel(string? label, int expected)
        => Assert.Equal(expected, (await GetFromJson(ServerPlatform.Linux, Release([Asset(LinuxZip, label)])))?.StartScript);

    private static Task<ReleaseInfo?> Get(ServerPlatform platform, params string[] names)
        => GetFromJson(platform, Release([.. names.Select(name => Asset(name, name == LinuxZip ? name + " (Startskript 5)" : ""))]));

    private static async Task<ReleaseInfo?> GetFromJson(ServerPlatform platform, string json)
    {
        using HttpClient client = new(new FakeHandler(json));
        return await new GitHubReleaseSource(client, platform).GetLatest(TestContext.Current.CancellationToken);
    }

    private static object Asset(string name, string? label)
        => new { name, label, state = "uploaded", size = name == LinuxZip ? 200 : 100, digest = "sha256:" + new string(name == LinuxZip ? '2' : '1', 64) };

    private static string Release(object[] assets)
        => JsonSerializer.Serialize(new { tag_name = "v3.1.0", draft = false, prerelease = false, published_at = "2026-12-31T23:48:03Z", body = Notes, assets });

    private sealed class FakeHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }
}
