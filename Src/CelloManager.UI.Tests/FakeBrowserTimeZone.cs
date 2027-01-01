// ReSharper disable All

namespace CelloManager.UI.Tests;

/// <summary>A browser far away from the server, so that the time of the server would be noticed.</summary>
internal sealed class FakeBrowserTimeZone : IBrowserTimeZone
{
    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.CreateCustomTimeZone("Browser", TimeSpan.FromHours(13), "Browser", "Browser");

    public Task<TimeZoneInfo> Get() => Task.FromResult(Zone);
}
