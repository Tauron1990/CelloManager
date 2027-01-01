using System.Globalization;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Https;

namespace CelloManager.UI.ViewModels.Https;

/// <summary>Describes the state of HTTPS. Dates are those of the UTC time, so that the server and every browser name the same day.</summary>
public static class HttpsTexts
{
    public static string DescribeExpiry(HttpsExpiry expiry)
    {
        string end = expiry.IsExpired ? $"ist am {FormatDate(expiry.Date)} abgelaufen" : $"läuft am {FormatDate(expiry.Date)} ab";
        return expiry.IsRoot
            ? $"Das Stammzertifikat von CelloManager {end}. Bitte am Server-PC ein neues erstellen."
            : $"Das Zertifikat für HTTPS {end}. Bitte am Server-PC erneuern.";
    }

    public static string DescribeState(HttpsState state)
        => state switch
        {
            HttpsState.Off => "Ausgeschaltet",
            HttpsState.Running => "Eingeschaltet",
            _ => "Eingeschaltet, aber gestört",
        };

    public static string? DescribeCertificate(HttpsStatus status)
        => status switch
        {
            { Certificate: null } => null,
            { Certificate: { IsGenerated: true } certificate } => $"Zertifikat: von CelloManager erstellt, gültig bis {FormatDate(certificate.ExpiresAt)}, erneuert sich von selbst",
            { Certificate: { } certificate, Expiry: { IsExpired: true, IsRoot: false } } => $"Zertifikat: eigene Datei, abgelaufen am {FormatDate(certificate.ExpiresAt)}",
            { Certificate: { } certificate } => $"Zertifikat: eigene Datei, gültig bis {FormatDate(certificate.ExpiresAt)}",
        };

    public static string? DescribeUncoveredNames(HttpsCertificate? certificate)
        => certificate switch
        {
            null or { UncoveredNames.IsEmpty: true } => null,
            { IsGenerated: true } => $"Das Stammzertifikat gilt nicht für: {string.Join(", ", certificate.UncoveredNames)}. Unter diesen Namen warnt der Browser. Abhilfe schafft ein neues Stammzertifikat.",
            _ => $"Das Zertifikat gilt nicht für den Rechnernamen {certificate.UncoveredNames[0]}. Unter diesem Namen warnt der Browser.",
        };

    public static string? DescribeRestart(HttpsRestart restart)
        => restart switch
        {
            HttpsRestart.Running => "CelloManager startet gerade neu.",
            HttpsRestart.ByHand => "Bitte CelloManager auf dem Server-PC neu starten, damit die Änderung wirkt.",
            _ => null,
        };

    /// <summary>Returns why nothing can be changed here, or null if it can be changed or the access is still unknown.</summary>
    public static string? DescribeLock(bool isFixed, FeedbackAccess? access)
    {
        if(isFixed) return "Die Einstellungen stehen in der Konfiguration des Servers (appsettings.json, Umgebungsvariable oder Argument) und lassen sich nur dort ändern.";

        return access switch
        {
            null or FeedbackAccess.ServerPc => null,
            FeedbackAccess.Container => "Im Container lässt sich HTTPS nur über die Konfiguration einstellen.",
            _ => "Ändern lässt sich HTTPS nur an dem PC, auf dem der Server läuft.",
        };
    }

    /// <summary>Says in a question what the change means for the running server.</summary>
    public static string DescribeNeededRestart(bool canRestart)
        => canRestart
            ? "CelloManager startet dafür neu und ist kurz für niemanden erreichbar. Nicht gespeicherte Eingaben gehen in allen Browsern verloren."
            : "Danach ist CelloManager auf dem Server-PC von Hand neu zu starten.";

    public static string DescribeFirewall(int port) => $"Der Port {port} muss in der Firewall des Server-PCs freigegeben sein.";

    private static string FormatDate(DateTimeOffset date) => date.UtcDateTime.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}
