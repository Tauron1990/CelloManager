namespace ColloManager.Services.Logic.Https;

/// <summary>What is entered to turn HTTPS on or to change its certificate.</summary>
/// <param name="Port">Port of HTTPS.</param>
/// <param name="CertificateFile">Path on the PC of the server; null or blank if CelloManager creates the certificate.</param>
/// <param name="KeyFile">Path of the key file of a PEM certificate, or null.</param>
/// <param name="Password">New password, or null.</param>
/// <param name="KeepPassword">Whether the stored password stays; <paramref name="Password" /> is ignored then.</param>
public sealed record HttpsInput(int Port, string? CertificateFile = null, string? KeyFile = null, string? Password = null, bool KeepPassword = false)
{
    /// <summary>The generated text would contain the password.</summary>
    public override string ToString() => $"{nameof(HttpsInput)} {{ {nameof(Port)} = {Port}, {nameof(CertificateFile)} = {CertificateFile} }}";
}
