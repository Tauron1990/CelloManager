using System.Security.Cryptography.X509Certificates;
using ColloManager.Services.Logic.Https;

namespace CelloManager.Core.Logic.Https;

/// <param name="Tls">The certificate for new connections.</param>
/// <param name="Info">What every browser may see of it.</param>
/// <param name="Root">The root certificate without its private key; null for an own file.</param>
/// <param name="Problem">Why it could not be replaced, although that is necessary.</param>
internal sealed record LoadedCertificate(TlsCertificate Tls, HttpsCertificate Info, X509Certificate2? Root, string? Problem);
