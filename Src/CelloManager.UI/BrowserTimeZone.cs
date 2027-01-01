using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace CelloManager.UI;

/// <summary>On the server the local time would be that of the server, so the browser has to be asked there.</summary>
public sealed class BrowserTimeZone(IJSRuntime runtime, ILogger<BrowserTimeZone> logger) : IBrowserTimeZone
{
    public Task<TimeZoneInfo> Get() => throw new NotImplementedException();
}
