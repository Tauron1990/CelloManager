using System.Collections.Immutable;
using System.Net;
using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Creates the root certificate and the certificate of the server. The root certificate can only confirm the names of this
///     server and private addresses, so a stolen key is of no use for websites on the internet.
/// </summary>
public static class CertificateAuthority
{
    /// <summary>Returns the names in the form that certificates use. Addresses and names that cannot be used are left out.</summary>
    public static ImmutableList<string> NormalizeNames(IEnumerable<string> names) => throw new NotImplementedException();

    public static X509Certificate2 CreateRoot(string computerName, IEnumerable<string> names, DateTimeOffset now) => throw new NotImplementedException();

    /// <param name="root">Root certificate with its private key.</param>
    /// <param name="names">Names that the root certificate covers.</param>
    /// <param name="addresses">Private addresses.</param>
    /// <param name="now">Current time.</param>
    public static X509Certificate2 CreateServer(X509Certificate2 root, IEnumerable<string> names, IEnumerable<IPAddress> addresses, DateTimeOffset now) => throw new NotImplementedException();

    /// <summary>Returns whether the root certificate may confirm the name.</summary>
    public static bool Covers(X509Certificate2 root, string name) => throw new NotImplementedException();
}
