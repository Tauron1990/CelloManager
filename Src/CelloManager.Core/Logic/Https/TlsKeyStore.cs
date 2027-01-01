using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Windows performs the TLS handshake in another process, which cannot use a private key that exists only in memory. The
///     key is therefore stored under a fixed name in the key store of the user, which protects it, and cannot be exported.
///     With a random name, every start would leave another key behind, because closing the window ends the server at once.
/// </summary>
public sealed class TlsKeyStore(string directory) : IDisposable
{
    private int _next;

    // Two names, so that a new certificate does not replace the key of the one still in use.
    public IReadOnlyList<string> KeyNames { get; } = CreateNames(directory);

    /// <summary>Returns a certificate that the server can use. The given one needs an exportable private key.</summary>
    public X509Certificate2 Prepare(X509Certificate2 certificate)
    {
        if(!OperatingSystem.IsWindows()) return certificate;

        X509Certificate2 prepared = Store(certificate, KeyNames[_next]);
        _next = (_next + 1) % KeyNames.Count;
        return prepared;
    }

    public void Dispose()
    {
        if(!OperatingSystem.IsWindows()) return;

        foreach (string name in KeyNames) Delete(name);
    }

    private static string[] CreateNames(string directory)
    {
        string id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(directory).ToUpperInvariant())))[..16];
        return [$"CelloManager.Https.{id}.A", $"CelloManager.Https.{id}.B"];
    }

    [SupportedOSPlatform("windows")]
    private static void Delete(string name)
    {
        try
        {
            if(!CngKey.Exists(name)) return;

            using CngKey key = CngKey.Open(name);
            key.Delete();
        }
        catch (CryptographicException)
        {
            // The next start overwrites the key.
        }
    }

    [SupportedOSPlatform("windows")]
    private static X509Certificate2 Store(X509Certificate2 certificate, string name)
    {
        using RSA? rsa = certificate.GetRSAPrivateKey();
        using ECDsa? ecdsa = certificate.GetECDsaPrivateKey();
        byte[] data = ((AsymmetricAlgorithm?)rsa ?? ecdsa ?? throw new HttpsException("Die Art des privaten Schlüssels wird nicht unterstützt. Möglich sind RSA und ECDSA.")).ExportPkcs8PrivateKey();
        try
        {
            using CngKey temporary = CngKey.Import(data, CngKeyBlobFormat.Pkcs8PrivateBlob);
            temporary.SetProperty(new CngProperty("Export Policy", BitConverter.GetBytes((int)CngExportPolicies.AllowPlaintextExport), CngPropertyOptions.None));
            CngKeyBlobFormat format = rsa is null ? CngKeyBlobFormat.EccPrivateBlob : new CngKeyBlobFormat("RSAPRIVATEBLOB");
            CngKeyCreationParameters parameters = new()
                                                  {
                                                      KeyCreationOptions = CngKeyCreationOptions.OverwriteExistingKey,
                                                      ExportPolicy = CngExportPolicies.None,
                                                      Parameters = { new CngProperty(format.Format, temporary.Export(format), CngPropertyOptions.None) },
                                                  };
            using CngKey key = CngKey.Create(rsa is null ? temporary.Algorithm : CngAlgorithm.Rsa, name, parameters);
            return Combine(certificate, key, rsa is not null);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(data);
        }
    }

    [SupportedOSPlatform("windows")]
    private static X509Certificate2 Combine(X509Certificate2 certificate, CngKey key, bool isRsa)
    {
        using X509Certificate2 publicPart = X509CertificateLoader.LoadCertificate(certificate.RawData);
        if(isRsa)
        {
            using RSACng rsa = new(key);
            return publicPart.CopyWithPrivateKey(rsa);
        }

        using ECDsaCng ecdsa = new(key);
        return publicPart.CopyWithPrivateKey(ecdsa);
    }
}
