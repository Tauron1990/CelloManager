using System.Collections.Immutable;
using System.Formats.Asn1;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Creates the root certificate and the certificate of the server. The root certificate can only confirm the names of this
///     server and private addresses, so a stolen key is of no use for websites on the internet.
/// </summary>
public static class CertificateAuthority
{
    private const int RootYears = 10;
    private const int ServerDays = 90;
    private const string NameConstraints = "2.5.29.30";
    private const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";

    private static readonly Asn1Tag PermittedSubtrees = new(TagClass.ContextSpecific, 0);
    private static readonly Asn1Tag DnsName = new(TagClass.ContextSpecific, 2);
    private static readonly Asn1Tag IpAddress = new(TagClass.ContextSpecific, 7);

    /// <summary>Returns the names in the form that certificates use. Addresses and names that cannot be used are left out.</summary>
    public static ImmutableList<string> NormalizeNames(IEnumerable<string> names)
        => [.. names.Select(ToAscii).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Returns the name in the form that certificates use, or null for an address or a name that cannot be used.</summary>
    public static string? ToAscii(string name)
    {
        if(IPAddress.TryParse(name, out _)) return null;

        string result;
        try
        {
            // Also rejects an ASCII name with an empty or too long part, which no certificate can contain.
            result = new IdnMapping().GetAscii(name);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return result.Length > 0 && result.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.') ? result : null;
    }

    public static X509Certificate2 CreateRoot(string computerName, IEnumerable<string> names, DateTimeOffset now)
    {
        using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        X500DistinguishedNameBuilder subject = new();
        subject.AddCommonName($"CelloManager Stammzertifikat {computerName}");
        CertificateRequest request = new(subject.Build(), key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(certificateAuthority: true, hasPathLengthConstraint: true, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ServerAuthentication)], critical: false));
        request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, critical: false));
        request.CertificateExtensions.Add(new X509Extension(NameConstraints, EncodeConstraints(NormalizeNames(names)), critical: true));
        return request.CreateSelfSigned(now.AddDays(-1), now.AddYears(RootYears));
    }

    /// <param name="root">Root certificate with its private key.</param>
    /// <param name="names">Names that the root certificate covers.</param>
    /// <param name="addresses">Private addresses.</param>
    /// <param name="now">Current time.</param>
    public static X509Certificate2 CreateServer(X509Certificate2 root, IEnumerable<string> names, IEnumerable<IPAddress> addresses, DateTimeOffset now)
    {
        using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        CertificateRequest request = new("CN=CelloManager", key, HashAlgorithmName.SHA256);
        SubjectAlternativeNameBuilder alternatives = new();
        foreach (string name in names) alternatives.AddDnsName(name);
        foreach (IPAddress address in addresses) alternatives.AddIpAddress(address);
        request.CertificateExtensions.Add(alternatives.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(certificateAuthority: false, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ServerAuthentication)], critical: false));
        request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(root, includeKeyIdentifier: true, includeIssuerAndSerial: false));

        // A serial number must be positive.
        byte[] serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7F;
        DateTimeOffset start = now.AddDays(-1);
        using X509Certificate2 certificate = request.Create(root, start > root.Start ? start : root.Start, GetServerEnd(root, now), serial);
        return certificate.CopyWithPrivateKey(key);
    }

    /// <summary>Returns until when a certificate of the server would be valid that is created now.</summary>
    public static DateTimeOffset GetServerEnd(X509Certificate2 root, DateTimeOffset now)
    {
        DateTimeOffset end = now.AddDays(ServerDays);
        return end < root.End ? end : root.End;
    }

    /// <summary>Returns whether the root certificate may confirm the name.</summary>
    public static bool Covers(X509Certificate2 root, string name)
        => root.Extensions.FirstOrDefault(extension => string.Equals(extension.Oid?.Value, NameConstraints, StringComparison.Ordinal)) is { } constraints
        && ReadNames(constraints.RawData).Any(permitted => name.Equals(permitted, StringComparison.OrdinalIgnoreCase) || name.EndsWith($".{permitted}", StringComparison.OrdinalIgnoreCase));

    /// <summary>Returns whether a browser accepts the certificate for this name or address.</summary>
    public static bool IsValidFor(X509Certificate2 certificate, string name)
        => (IPAddress.TryParse(name, out _) ? name : ToAscii(name)) is { } host
        && Uri.CheckHostName(host) != UriHostNameType.Unknown
        && certificate.MatchesHostname(host, allowWildcards: true, allowCommonName: false);

    // A kind of name that is not mentioned would stay unrestricted, so names and addresses are both listed.
    private static byte[] EncodeConstraints(IEnumerable<string> names)
    {
        AsnWriter writer = new(AsnEncodingRules.DER);
        using (writer.PushSequence())
        using (writer.PushSequence(PermittedSubtrees))
        {
            foreach (string name in names)
            {
                using (writer.PushSequence()) writer.WriteCharacterString(UniversalTagNumber.IA5String, name, DnsName);
            }

            foreach (IPNetwork network in PrivateNetworks.All)
            {
                using (writer.PushSequence()) writer.WriteOctetString([.. network.BaseAddress.GetAddressBytes(), .. GetMask(network)], IpAddress);
            }
        }

        return writer.Encode();
    }

    private static byte[] GetMask(IPNetwork network)
    {
        byte[] mask = new byte[network.BaseAddress.GetAddressBytes().Length];
        for (int bit = 0; bit < network.PrefixLength; bit++) mask[bit / 8] |= (byte)(0x80 >> (bit % 8));
        return mask;
    }

    private static List<string> ReadNames(byte[] constraints)
    {
        List<string> names = [];
        AsnReader permitted = new AsnReader(constraints, AsnEncodingRules.DER).ReadSequence().ReadSequence(PermittedSubtrees);
        while (permitted.HasData)
        {
            AsnReader subtree = permitted.ReadSequence();
            if(subtree.PeekTag().HasSameClassAndValue(DnsName)) names.Add(subtree.ReadCharacterString(UniversalTagNumber.IA5String, DnsName));
        }

        return names;
    }
}
