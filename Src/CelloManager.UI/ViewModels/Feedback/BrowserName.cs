using System.Text.RegularExpressions;
using ColloManager.Services.Logic.Feedback;

namespace CelloManager.UI.ViewModels.Feedback;

/// <summary>Shortens the description that a browser sends of itself to what helps with an error.</summary>
public static partial class BrowserName
{
    public static string Describe(string userAgent)
    {
        if(string.IsNullOrWhiteSpace(userAgent))
        {
            return "Unbekannter Browser";
        }

        Match match = BrowserPattern().Match(userAgent);
        return match.Success
            ? $"{GetName(match.Groups["name"].Value)} {match.Groups["version"].Value} unter {GetSystem(userAgent)}"
            : FeedbackRules.Shorten(userAgent, FeedbackRules.MaxDetailLength);
    }

    private static string GetName(string name)
        => name switch
        {
            "Edg" or "EdgA" or "EdgiOS" => "Edge",
            "OPR" => "Opera",
            "FxiOS" => "Firefox",
            "CriOS" => "Chrome",
            "Version" => "Safari",
            _ => name,
        };

    // Android also names Linux, and iOS names Mac OS X, so the order matters.
    private static string GetSystem(string userAgent)
    {
        if(Contains("Android")) return "Android";
        if(Contains("iPhone") || Contains("iPad")) return "iOS";
        if(Contains("Windows")) return "Windows";
        if(Contains("Mac OS X")) return "macOS";

        return Contains("Linux") ? "Linux" : "unbekanntem System";

        bool Contains(string word) => userAgent.Contains(word, StringComparison.Ordinal);
    }

    // Edge and Opera also contain "Chrome", so the alternatives are tried over the whole text one after the other.
    [GeneratedRegex(
        @"^.*?(?:(?<name>EdgiOS|EdgA|Edg|OPR|FxiOS|Firefox|CriOS)/(?<version>\d{1,6}))|^.*?(?:(?<name>Chrome)/(?<version>\d{1,6}))|^.*?(?:(?<name>Version)/(?<version>\d{1,6}).*Safari/)",
        RegexOptions.CultureInvariant | RegexOptions.Singleline,
        1000)]
    private static partial Regex BrowserPattern();
}
