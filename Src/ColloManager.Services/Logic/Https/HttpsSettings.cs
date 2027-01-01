namespace ColloManager.Services.Logic.Https;

/// <summary>The settings as every browser may see them.</summary>
/// <param name="IsEnabled">Whether HTTPS is turned on, if necessary only after the next restart.</param>
/// <param name="Port">Port of HTTPS.</param>
/// <param name="CertificateFile">Path of the own certificate on the PC of the server; null if CelloManager creates it.</param>
/// <param name="KeyFile">Path of the own key file, or null.</param>
/// <param name="HasPassword">Whether a password is stored; the password itself never leaves the server.</param>
/// <param name="AllowHttp">Whether other computers may use HTTP as well.</param>
public sealed record HttpsSettings(
    bool IsEnabled = false,
    int Port = HttpsSettings.DefaultPort,
    string? CertificateFile = null,
    string? KeyFile = null,
    bool HasPassword = false,
    bool AllowHttp = true)
{
    public const int DefaultPort = 5001;
}
