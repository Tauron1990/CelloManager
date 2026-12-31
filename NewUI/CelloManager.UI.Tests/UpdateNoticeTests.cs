// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Layout;
using ColloManager.Services.Logic.Updates;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Covers the notice above every page and the reload after an update.</summary>
public sealed class UpdateNoticeTests : EditorTestContext
{
    private const string UpdateLink = "a[href='options/update']";
    private const string ReloadButton = "Neu laden";

    private static readonly UpdateRelease Release = new("99.10.0", "Neues", DateTimeOffset.UnixEpoch, "https://github.com/Tauron1990/CelloManager/releases/tag/v99.10.0");

    [Fact]
    public async Task NothingIsShownWithoutANewVersion()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();
        Updates.Change(status => status with { LastCheck = DateTimeOffset.UtcNow, CheckError = "offline" });
        await Task.Delay(100, Xunit.TestContext.Current.CancellationToken);

        Assert.Empty(layout.FindAll(UpdateLink));
        Assert.Empty(ReloadButtons(layout));
        Assert.Equal(0, Reloader.Reloads);
    }

    [Fact]
    public void NewVersionIsAnnouncedWithALinkToTheOptions()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Updates.Change(status => status with { Available = Release });

        layout.WaitForAssertion(() =>
                                {
                                    Assert.Single(layout.FindAll(UpdateLink));
                                    Assert.Contains("99.10.0", layout.Markup, StringComparison.Ordinal);
                                });
    }

    [Theory]
    [InlineData(UpdateStep.Downloading, "42 %")]
    [InlineData(UpdateStep.Verifying, "geprüft")]
    [InlineData(UpdateStep.Extracting, "entpackt")]
    [InlineData(UpdateStep.Restarting, "neu gestartet")]
    public void ProgressIsShownOnEveryPage(UpdateStep step, string expected)
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Updates.Change(status => status with { Available = Release, Step = step, Progress = 42 });

        layout.WaitForAssertion(() => Assert.Contains(expected, layout.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task OtherServerVersionReloadsThePageOnce()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Updates.Change(status => status with { InstalledVersion = "99.10.0" });
        await WaitUntil(() => Reloader.Reloads == 1);
        Updates.Change(status => status with { LastCheck = DateTimeOffset.UtcNow });
        await Task.Delay(100, Xunit.TestContext.Current.CancellationToken);

        Assert.Equal((1, "99.10.0"), (Reloader.Reloads, Reloader.Remembered));
    }

    [Fact]
    public async Task IfTheReloadDidNotHelpTheUserIsAsked()
    {
        Reloader.Remembered = "99.10.0";
        Updates.Change(status => status with { InstalledVersion = "99.10.0" });

        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        layout.WaitForAssertion(() => Assert.Single(ReloadButtons(layout)));
        Assert.Equal(0, Reloader.Reloads);

        await Assert.Single(ReloadButtons(layout)).ClickAsync();
        Assert.Equal(1, Reloader.Reloads);
    }

    [Fact]
    public void WithoutAMemoryTheUserIsAskedAtOnce()
    {
        Reloader.CanRemember = false;
        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        Updates.Change(status => status with { InstalledVersion = "99.10.0" });

        layout.WaitForAssertion(() => Assert.Single(ReloadButtons(layout)));
        Assert.Equal(0, Reloader.Reloads);
    }

    [Fact]
    public async Task LaterUpdateReloadsAgain()
    {
        Reloader.Remembered = "98.0.0";
        Render<MainLayout>();

        Updates.Change(status => status with { InstalledVersion = "99.10.0" });

        await WaitUntil(() => Reloader.Reloads == 1);
        Assert.Equal("99.10.0", Reloader.Remembered);
    }

    [Fact]
    public async Task SuccessIsReportedAfterTheReload()
    {
        Reloader.Remembered = FakeUpdateManager.ClientVersion;

        IRenderedComponent<MainLayout> layout = Render<MainLayout>();

        layout.WaitForAssertion(() => Assert.Contains($"auf Version {FakeUpdateManager.ClientVersion} aktualisiert", layout.Markup, StringComparison.Ordinal));
        await WaitUntil(() => Reloader.Remembered is null);
        Assert.Equal(0, Reloader.Reloads);
    }

    private static IElement[] ReloadButtons(IRenderedComponent<MainLayout> layout)
        => [.. layout.FindAll("button").Where(button => button.TextContent.Trim() == ReloadButton)];
}
