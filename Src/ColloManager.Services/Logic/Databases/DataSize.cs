using System.Globalization;

namespace ColloManager.Services.Logic.Databases;

public static class DataSize
{
    private const double Kilobyte = 1_000;
    private const double Megabyte = 1_000_000;

    // Smaller values would be shown as 0,0 MB.
    private const long SmallestMegabytes = 50_000;

    /// <summary>Describes a number of bytes for the user, for example 4,2 MB or 20 kB.</summary>
    public static string Format(long bytes)
        => bytes < SmallestMegabytes
            ? $"{(bytes / Kilobyte).ToString("F0", CultureInfo.CurrentCulture)} kB"
            : $"{(bytes / Megabyte).ToString("F1", CultureInfo.CurrentCulture)} MB";
}
