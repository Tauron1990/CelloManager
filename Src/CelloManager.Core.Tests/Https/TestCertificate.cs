// ReSharper disable All

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace CelloManager.Core.Tests.Https;

/// <summary>Creates certificates at run time; no key is stored in the repository.</summary>
internal static class TestCertificate
{
    public const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";
    public const string ClientAuthentication = "1.3.6.1.5.5.7.3.2";

    public static X509Certificate2 Create(string name, DateTimeOffset end, string? purpose = ServerAuthentication, bool isRsa = false)
    {
        using RSA rsa = RSA.Create(2048);
        using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        CertificateRequest request = isRsa
            ? new CertificateRequest($"CN={name}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            : new CertificateRequest($"CN={name}", ecdsa, HashAlgorithmName.SHA256);
        SubjectAlternativeNameBuilder names = new();
        names.AddDnsName(name);
        request.CertificateExtensions.Add(names.Build());
        if(purpose is not null) request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(purpose)], false));
        return request.CreateSelfSigned(end.AddYears(-1), end);
    }

    public static void WritePfx(string path, X509Certificate2 certificate, string? password) => File.WriteAllBytes(path, certificate.Export(X509ContentType.Pkcs12, password));

    public static string GetKeyPem(X509Certificate2 certificate, string? password = null)
    {
        using AsymmetricAlgorithm key = (AsymmetricAlgorithm?)certificate.GetRSAPrivateKey() ?? certificate.GetECDsaPrivateKey()!;
        return password is null
            ? key.ExportPkcs8PrivateKeyPem()
            : key.ExportEncryptedPkcs8PrivateKeyPem(password, new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1000));
    }

    /// <summary>Issues a certificate for any purpose and name, as a thief of the root certificate would.</summary>
    public static X509Certificate2 Issue(X509Certificate2 root, string[] names, string[] addresses, string purpose = ServerAuthentication)
    {
        using ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        CertificateRequest request = new("CN=Test", key, HashAlgorithmName.SHA256);
        SubjectAlternativeNameBuilder alternatives = new();
        foreach (string name in names) alternatives.AddDnsName(name);
        foreach (string address in addresses) alternatives.AddIpAddress(IPAddress.Parse(address));
        request.CertificateExtensions.Add(alternatives.Build());
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(purpose)], false));
        return request.Create(root, root.NotBefore, root.NotAfter, [1, 2, 3, 4]);
    }

    /// <summary>Checks the certificate as a computer that trusts only the root certificate.</summary>
    public static bool IsTrusted(X509Certificate2 certificate, X509Certificate2 root, DateTimeOffset now)
    {
        using X509Certificate2 publicRoot = X509CertificateLoader.LoadCertificate(root.RawData);
        using X509Chain chain = new();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(publicRoot);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.VerificationTime = now.UtcDateTime.ToLocalTime();
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid(ServerAuthentication));
        return chain.Build(certificate);
    }
}
