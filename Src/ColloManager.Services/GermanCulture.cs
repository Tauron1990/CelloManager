using System.Globalization;

namespace ColloManager.Services;

/// <summary>The application is only available in German, so numbers, dates and sorting are German as well, whatever the system or the browser uses.</summary>
public static class GermanCulture
{
    /// <summary>Also the value of <c>applicationCulture</c> in App.razor and index.html, which selects the data that WebAssembly loads.</summary>
    public const string Name = "de-DE";

    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo(Name);

    /// <summary>Call it first, because existing threads may keep their culture.</summary>
    public static void UseEverywhere()
    {
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
    }
}
