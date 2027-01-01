// ReSharper disable All

using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>On the server circuit the time zone has to come from the browser.</summary>
public sealed class BrowserTimeZoneTests : BunitContext
{
    private const string Module = "./_content/CelloManager.UI/browserTime.js";

    [Fact]
    public async Task ZoneIsReadFromTheBrowserOnce()
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(Module);
        module.Setup<string>("getTimeZone").SetResult("Asia/Tokyo");
        BrowserTimeZone zone = new(JSInterop.JSRuntime, NullLogger<BrowserTimeZone>.Instance);

        Assert.Equal(TimeSpan.FromHours(9), (await zone.Get()).BaseUtcOffset);
        Assert.Equal(TimeSpan.FromHours(9), (await zone.Get()).BaseUtcOffset);

        Assert.Single(module.Invocations["getTimeZone"]);
    }

    [Theory]
    [InlineData("Nowhere/Unknown")]
    [InlineData(null)]
    public async Task UnknownZoneFallsBackToTheLocalOne(string? name)
    {
        BunitJSModuleInterop module = JSInterop.SetupModule(Module);
        if(name is null)
        {
            module.Setup<string>("getTimeZone").SetException(new JSException("not available"));
        }
        else
        {
            module.Setup<string>("getTimeZone").SetResult(name);
        }

        Assert.Equal(TimeZoneInfo.Local, await new BrowserTimeZone(JSInterop.JSRuntime, NullLogger<BrowserTimeZone>.Instance).Get());
    }
}
