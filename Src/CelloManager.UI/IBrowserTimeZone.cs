namespace CelloManager.UI;

public interface IBrowserTimeZone
{
    /// <summary>Returns the time zone of the browser, or the local one if it cannot be determined. Never fails.</summary>
    Task<TimeZoneInfo> Get();
}
