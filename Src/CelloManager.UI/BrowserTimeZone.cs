using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace CelloManager.UI;

/// <summary>On the server the local time would be that of the server, so the browser has to be asked there.</summary>
public sealed class BrowserTimeZone(IJSRuntime runtime, ILogger<BrowserTimeZone> logger) : IBrowserTimeZone
{
    private TimeZoneInfo? _timeZone;

    public async Task<TimeZoneInfo> Get()
    {
        // In the browser the local time zone is already the right one.
        if(OperatingSystem.IsBrowser())
        {
            return TimeZoneInfo.Local;
        }

        try
        {
            if(_timeZone is null)
            {
                IJSObjectReference module = await runtime.InvokeAsync<IJSObjectReference>("import", "./_content/CelloManager.UI/browserTime.js").ConfigureAwait(true);
                await using (module.ConfigureAwait(true))
                {
                    _timeZone = TimeZoneInfo.FindSystemTimeZoneById(await module.InvokeAsync<string>("getTimeZone").ConfigureAwait(true));
                }
            }

            return _timeZone;
        }
        catch (Exception error)
        {
            logger.LogDebug(new EventId(12000, "BrowserTimeZoneUnknown"), error, "The time zone of the browser could not be determined");
            return TimeZoneInfo.Local;
        }
    }
}
