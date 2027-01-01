using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Windows performs the TLS handshake in another process, which cannot use a private key that exists only in memory. The
///     key is therefore stored under a fixed name in the key store of the user, which protects it, and cannot be exported.
///     With a random name, every start would leave another key behind, because closing the window ends the server at once.
/// </summary>
#pragma warning disable CS9113
public sealed class TlsKeyStore(string directory) : IDisposable
#pragma warning restore CS9113
{
    // Two names, so that a new certificate does not replace the key of the one still in use.
    public IReadOnlyList<string> KeyNames => throw new NotImplementedException();

    /// <summary>Returns a certificate that the server can use. The given one needs an exportable private key.</summary>
    public X509Certificate2 Prepare(X509Certificate2 certificate) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
