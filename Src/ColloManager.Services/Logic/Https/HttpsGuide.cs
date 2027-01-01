using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Https;

/// <summary>Texts that the options and the page for computers without HTTPS share.</summary>
public static class HttpsGuide
{
    /// <summary>Relative to the base address of the application.</summary>
    public const string RootCertificatePath = "api/https-manager/root-certificate";

    public const string RootCertificateName = "CelloManager-Stammzertifikat.crt";

    /// <summary>The steps for Windows; no administrator is needed.</summary>
    public static ImmutableList<string> Steps { get; } =
    [
        "Das Stammzertifikat herunterladen. Warnt der Browser vor der Datei, „Behalten“ wählen.",
        "Die heruntergeladene Datei doppelt anklicken und „Öffnen“ wählen.",
        "Im Tab „Details“ das Feld „Fingerabdruck“ mit der Anzeige am Server-PC vergleichen: dort in CelloManager unter „Optionen“, „HTTPS“. Weicht er ab, abbrechen und nichts installieren.",
        "Im Tab „Allgemein“ auf „Zertifikat installieren“ klicken, „Aktueller Benutzer“ lassen und „Weiter“ wählen.",
        "„Alle Zertifikate in folgendem Speicher speichern“ wählen, auf „Durchsuchen“ klicken und „Vertrauenswürdige Stammzertifizierungsstellen“ auswählen.",
        "„Weiter“ und „Fertig stellen“ wählen und die Sicherheitswarnung mit „Ja“ bestätigen.",
        "Den Browser vollständig schließen, neu öffnen und die Adresse mit „https://“ aufrufen.",
    ];

    /// <summary>Hint for all other systems.</summary>
    public const string OtherSystems = "Linux und Android beschreibt die Datei LIESMICH.txt von CelloManager.";

    /// <summary>Groups the digits of a fingerprint in pairs, for example 3A:91:C4.</summary>
    public static string FormatFingerprint(string digits) => string.Join(':', digits.Chunk(2).Select(pair => new string(pair)));
}
