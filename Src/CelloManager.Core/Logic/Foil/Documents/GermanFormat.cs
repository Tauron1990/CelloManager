using System.Globalization;
using ColloManager.Services;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>German texts of the documents, whatever the language of the caller is.</summary>
internal static class GermanFormat
{
    private static readonly CultureInfo Culture = GermanCulture.Culture;

    public static string Number(int value) => value.ToString("N0", Culture);

    public static string Time(DateTimeOffset value) => value.ToString("dd.MM.yyyy HH:mm", Culture);

    public static string Total(int rolls) => rolls == 1 ? "Gesamt: 1 Rolle" : $"Gesamt: {Number(rolls)} Rollen";

    /// <summary>Runs the action in German, which also the sorting of names depends on.</summary>
    public static TResult Run<TResult>(Func<TResult> action)
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = Culture;
            CultureInfo.CurrentUICulture = Culture;
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }
}
