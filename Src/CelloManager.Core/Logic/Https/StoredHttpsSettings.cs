using ColloManager.Services.Logic.Https;

namespace CelloManager.Core.Logic.Https;

/// <summary>The complete settings. Must never be sent to a browser or logged, because they contain the password.</summary>
public sealed record StoredHttpsSettings(
    bool IsEnabled = false,
    int Port = HttpsSettings.DefaultPort,
    string? CertificateFile = null,
    string? KeyFile = null,
    string? Password = null,
    bool AllowHttp = true)
{
    public HttpsSettings WithoutPassword() => throw new NotImplementedException();
}
