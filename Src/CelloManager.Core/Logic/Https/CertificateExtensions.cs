using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Logic.Https;

internal static class CertificateExtensions
{
    extension(X509Certificate2 certificate)
    {
        /// <summary>Start of the validity in UTC.</summary>
        public DateTimeOffset Start => new(certificate.NotBefore.ToUniversalTime());

        /// <summary>End of the validity in UTC.</summary>
        public DateTimeOffset End => new(certificate.NotAfter.ToUniversalTime());
    }
}
