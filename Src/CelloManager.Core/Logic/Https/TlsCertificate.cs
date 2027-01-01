using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Logic.Https;

/// <summary>A certificate that is ready for connections.</summary>
/// <param name="Certificate">Certificate with a private key that the system can use.</param>
/// <param name="Chain">The same with its intermediate certificates. Prepared only once, because every connection would otherwise look for missing ones, also in the network.</param>
public sealed record TlsCertificate(X509Certificate2 Certificate, SslStreamCertificateContext Chain)
{
    /// <param name="certificate">Certificate with a private key that the system can use.</param>
    /// <param name="intermediates">Other certificates of the file. Root certificates among them are left out, because every browser needs its own.</param>
    public static TlsCertificate Create(X509Certificate2 certificate, X509Certificate2Collection intermediates)
    {
        X509Certificate2Collection chain = [.. intermediates.Where(intermediate => !IsSelfSigned(intermediate))];
        return new TlsCertificate(certificate, SslStreamCertificateContext.Create(certificate, chain, offline: true));
    }

    private static bool IsSelfSigned(X509Certificate2 certificate) => certificate.SubjectName.RawData.AsSpan().SequenceEqual(certificate.IssuerName.RawData);
}
