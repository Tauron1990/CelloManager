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

    private const string Style = """
                                 :root { color-scheme: light dark; --text: #1b1b1f; --back: #f4f4f7; --card: #ffffff; --link: #0b57d0; --line: #c8c8d0; }
                                 @media (prefers-color-scheme: dark) { :root { --text: #e6e6ea; --back: #131316; --card: #1f1f24; --link: #a8c7fa; --line: #45454d; } }
                                 body { margin: 0; padding: 1rem; background: var(--back); color: var(--text); font: 1rem/1.5 system-ui, sans-serif; }
                                 main { max-width: 42rem; margin: 2rem auto; padding: 1rem 1.5rem; background: var(--card); border: 1px solid var(--line); border-radius: .75rem; }
                                 h1 { font-size: 1.4rem; line-height: 1.3; }
                                 h2 { font-size: 1.1rem; }
                                 a { color: var(--link); overflow-wrap: anywhere; }
                                 li { margin: .4rem 0; }
                                 code { overflow-wrap: anywhere; }
                                 """;

    public static string Create(HttpsServer server, HttpRequest request)
    {
        HttpsStatus status = server.CurrentStatus;
        string address = Encode(server.GetAddress(request.Host.Host));
        return $"""
                <!DOCTYPE html>
                <html lang="de">
                <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{Title}</title>
                <style>
                {Style}
                </style>
                </head>
                <body>
                <main>
                <h1>{Title}</h1>
                <p>Neue Adresse: <a href="{address}">{address}</a></p>
                {CreateFault(status)}{CreateSetup(status, request.PathBase)}</main>
                </body>
                </html>

                """;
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
