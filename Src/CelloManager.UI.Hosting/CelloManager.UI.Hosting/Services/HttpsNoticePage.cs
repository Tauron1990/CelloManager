using System.Text.Encodings.Web;
using CelloManager.Core.Logic.Https;
using ColloManager.Services.Logic.Https;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     The only page that other computers receive over HTTP after it was closed for them. It contains no data and needs no
///     other file, because every other request is rejected.
/// </summary>
public static class HttpsNoticePage
{
    private const string Title = "CelloManager ist nur noch verschlüsselt erreichbar";

    public static string Create(HttpsServer server, HttpRequest request)
    {
        HttpsStatus status = server.CurrentStatus;
        string address = Encode(server.GetAddress(request.Host.Host));
        return NoticePage.Create(Title, $"""
                <p>Neue Adresse: <a href="{address}">{address}</a></p>
                {CreateFault(status)}{CreateSetup(status, request.PathBase)}
                """);
    }

    // The problem itself is only shown in CelloManager, because it can contain paths of the server.
    private static string CreateFault(HttpsStatus status)
        => status.State == HttpsState.Faulted
            ? "<p><strong>Die verschlüsselte Verbindung ist zurzeit gestört.</strong> Die Störung lässt sich nur am Server-PC beheben: in CelloManager unter „Optionen“, „HTTPS“.</p>\n"
            : string.Empty;

    private static string CreateSetup(HttpsStatus status, PathString pathBase)
    {
        if(status.Certificate is not { RootSha1: { } sha1, RootSha256: { } sha256 }) return string.Empty;

        string steps = string.Join('\n', HttpsGuide.Steps.Select(step => $"<li>{Encode(step)}</li>"));
        return $"""
                <p>Zeigt der Browser dort eine Warnung, richten Sie diesen PC einmalig ein:</p>
                <p><a href="{Encode($"{pathBase.ToUriComponent()}/{HttpsGuide.RootCertificatePath}")}" download>Stammzertifikat herunterladen</a></p>
                <h2>Anleitung für Windows</h2>
                <ol>
                {steps}
                </ol>
                <p>{Encode(HttpsGuide.OtherSystems)}</p>
                <p>Fingerabdruck (SHA-1, wie ihn Windows zeigt):<br><code>{Encode(HttpsGuide.FormatFingerprint(sha1))}</code></p>
                <p>Fingerabdruck (SHA-256):<br><code>{Encode(HttpsGuide.FormatFingerprint(sha256))}</code></p>

                """;
    }

    private static string Encode(string text) => HtmlEncoder.Default.Encode(text);
}
