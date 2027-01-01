using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Logic.Https;

/// <summary>A certificate that is ready for connections.</summary>
/// <param name="Certificate">Certificate with a private key that the system can use.</param>
/// <param name="Chain">The same with its intermediate certificates; null if there are none.</param>
public sealed record TlsCertificate(X509Certificate2 Certificate, SslStreamCertificateContext? Chain);
