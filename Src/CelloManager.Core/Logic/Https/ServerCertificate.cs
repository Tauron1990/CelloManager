using System.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using ColloManager.Services.Logic.Https;

namespace CelloManager.Core.Logic.Https;

/// <summary>An own certificate as it was read from its file.</summary>
/// <param name="Certificate">Certificate with an exportable private key in memory.</param>
/// <param name="Intermediates">All other certificates of the file.</param>
public sealed record ServerCertificate(X509Certificate2 Certificate, X509Certificate2Collection Intermediates)
{
    private const int MaximumSize = 1024 * 1024;
    private const int WrongPassword = unchecked((int)0x80070056);
    private const string ServerAuthentication = "1.3.6.1.5.5.7.3.1";
    private const string AnyPurpose = "2.5.29.37.0";

    /// <summary>Changes with the content of the files, and also if they appear, disappear or become readable.</summary>
    public static string GetFingerprint(StoredHttpsSettings settings) => $"{GetFingerprint(settings.CertificateFile)}|{GetFingerprint(settings.KeyFile)}";

    /// <summary>Reads the own file. An expired certificate is accepted.</summary>
    /// <exception cref="HttpsException">The file cannot be used.</exception>
    public static ServerCertificate Read(StoredHttpsSettings settings)
    {
        byte[] data = ReadFile(settings.CertificateFile ?? string.Empty, HttpsField.CertificateFile);
        string text = Encoding.UTF8.GetString(data);
        ServerCertificate result = text.Contains("-----BEGIN ", StringComparison.Ordinal)
            ? ReadPem(text, settings)
            : ReadPfx(data, settings.Password);
        try
        {
            if(!IsForServers(result.Certificate)) throw new HttpsException("Das Zertifikat ist nicht für einen Server bestimmt.", HttpsField.CertificateFile);

            // Throws if the names are unreadable. That must be known before the key is stored, because it would replace one in use.
            _ = result.Certificate.MatchesHostname("localhost");
            return result;
        }
        catch (Exception exception)
        {
            result.Certificate.Dispose();
            if(exception is CryptographicException) throw CreateUnreadable();

            throw;
        }
    }

    private static string GetFingerprint(string? path)
    {
        if(path is null) return string.Empty;

        try
        {
            return Convert.ToHexString(SHA256.HashData(ReadLimited(path)));
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            return exception.GetType().Name;
        }
    }

    private static bool IsUnreadable(Exception exception) => exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or SecurityException;

    private static byte[] ReadFile(string path, HttpsField field)
    {
        try
        {
            if(!File.Exists(path)) throw new HttpsException($"Die Datei „{path}“ gibt es auf dem Server-PC nicht.", field);

            byte[] data = ReadLimited(path);
            return data.Length <= MaximumSize ? data : throw new HttpsException("Die Datei ist zu groß und kein Zertifikat.", field);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            throw new HttpsException($"Die Datei „{path}“ lässt sich nicht lesen.", field, exception);
        }
    }

    // One byte more than allowed shows that the file is too large. Nobody is kept from replacing the file meanwhile.
    private static byte[] ReadLimited(string path)
    {
        using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        byte[] buffer = new byte[Math.Min(stream.Length, MaximumSize) + 1];
        return buffer[..stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false)];
    }

    private static ServerCertificate ReadPfx(byte[] data, string? password)
    {
        X509Certificate2Collection all;
        try
        {
            all = X509CertificateLoader.LoadPkcs12Collection(data, password, X509KeyStorageFlags.EphemeralKeySet | X509KeyStorageFlags.Exportable);
        }
        catch (CryptographicException exception) when (exception.HResult == WrongPassword)
        {
            throw new HttpsException(password is null ? "Die Datei braucht ein Passwort." : "Das Passwort ist falsch.", HttpsField.Password);
        }
        catch (CryptographicException)
        {
            throw CreateUnreadable();
        }

        if(all.Count == 0) throw CreateUnreadable();

        X509Certificate2 certificate = all.FirstOrDefault(candidate => candidate.HasPrivateKey) ?? throw new HttpsException("Die Datei enthält keinen privaten Schlüssel.", HttpsField.CertificateFile);
        all.Remove(certificate);
        return new ServerCertificate(certificate, all);
    }

    private static ServerCertificate ReadPem(string text, StoredHttpsSettings settings)
    {
        X509Certificate2Collection all = [];
        try
        {
            all.ImportFromPem(text);
        }
        catch (CryptographicException)
        {
            throw CreateUnreadable();
        }

        if(all.Count == 0) throw CreateUnreadable();

        using X509Certificate2 publicPart = all[0];
        all.RemoveAt(0);
        string keyText = settings.KeyFile is { } keyFile ? Encoding.UTF8.GetString(ReadFile(keyFile, HttpsField.KeyFile)) : text;
        if(!keyText.Contains("PRIVATE KEY-----", StringComparison.Ordinal))
        {
            throw settings.KeyFile is null
                ? new HttpsException("Die Datei enthält keinen privaten Schlüssel. Bitte auch die Schlüsseldatei angeben.", HttpsField.CertificateFile)
                : new HttpsException("Die Schlüsseldatei enthält keinen privaten Schlüssel.", HttpsField.KeyFile);
        }

        return new ServerCertificate(AddKey(publicPart.ExportCertificatePem(), keyText, settings.Password), all);
    }

    private static X509Certificate2 AddKey(string certificate, string key, string? password)
    {
        bool isEncrypted = key.Contains("-----BEGIN ENCRYPTED PRIVATE KEY-----", StringComparison.Ordinal);
        if(isEncrypted && password is null) throw new HttpsException("Der private Schlüssel braucht ein Passwort.", HttpsField.Password);

        try
        {
            return isEncrypted ? X509Certificate2.CreateFromEncryptedPem(certificate, key, password) : X509Certificate2.CreateFromPem(certificate, key);
        }
        catch (Exception exception) when (exception is CryptographicException or ArgumentException)
        {
            // Without the cause, because its text could contain a part of the key.
            throw isEncrypted
                ? new HttpsException("Das Passwort ist falsch, oder der private Schlüssel passt nicht zum Zertifikat.", HttpsField.Password)
                : new HttpsException("Der private Schlüssel ist nicht lesbar oder passt nicht zum Zertifikat.", HttpsField.KeyFile);
        }
    }

    private static bool IsForServers(X509Certificate2 certificate)
        => certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>()
                      .All(purposes => purposes.EnhancedKeyUsages.Cast<Oid>().Any(purpose => purpose.Value is ServerAuthentication or AnyPurpose));

    private static HttpsException CreateUnreadable() => new("Die Datei enthält kein lesbares Zertifikat.", HttpsField.CertificateFile);
}
