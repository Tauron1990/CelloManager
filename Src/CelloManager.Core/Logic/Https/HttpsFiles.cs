using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using CelloManager.Core.Logic.Updates;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     The folder „Https“ beside the databases with the certificates, their private keys and the settings of the options. Only
///     the user who runs the server and administrators can read it.
/// </summary>
public sealed class HttpsFiles(string databaseDirectory)
{
    public const string FolderName = "Https";

    private const UnixFileMode UserOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private string RootFile => Path.Combine(Folder, "root.pem");

    private string ServerFile => Path.Combine(Folder, "server.pem");

    private string SettingsFile => Path.Combine(Folder, "settings.json");

    public string Folder { get; } = Path.Combine(databaseDirectory, FolderName);

    /// <summary>Whether CelloManager has already created a certificate, even if it is damaged.</summary>
    public bool HasCertificates => File.Exists(RootFile) || File.Exists(ServerFile);

    /// <summary>Returns null if nothing was stored yet.</summary>
    /// <exception cref="HttpsException">The settings are unreadable.</exception>
    public StoredHttpsSettings? ReadSettings()
    {
        try
        {
            if(!File.Exists(SettingsFile)) return null;

            if(JsonSerializer.Deserialize<StoredHttpsSettings>(File.ReadAllText(SettingsFile)) is { Port: >= 1 and <= 65535 } settings) return settings;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Not passed on, because its text could contain a part of the file.
        }

        throw new HttpsException("Die gespeicherten Einstellungen sind nicht lesbar. Bitte HTTPS neu einschalten oder ausschalten.");
    }

    public void WriteSettings(StoredHttpsSettings settings) => Write(SettingsFile, JsonSerializer.Serialize(settings));

    /// <summary>Returns the root certificate with its private key, or null if there is none.</summary>
    /// <exception cref="HttpsException">The root certificate is damaged.</exception>
    public X509Certificate2? ReadRoot()
    {
        X509Certificate2? root;
        try
        {
            root = ReadCertificate(RootFile);
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            throw CreateDamaged();
        }

        if(root is null || root.Extensions.OfType<X509BasicConstraintsExtension>().Any(constraints => constraints.CertificateAuthority)) return root;

        root.Dispose();
        throw CreateDamaged();

        static HttpsException CreateDamaged() => new("Das Stammzertifikat ist beschädigt.");
    }

    /// <summary>Returns the certificate of the server with its private key, or null if it has to be created again.</summary>
    public X509Certificate2? ReadServer(X509Certificate2 root)
    {
        try
        {
            X509Certificate2? server = ReadCertificate(ServerFile);
            if(server is null || IsSignedBy(server, root)) return server;

            server.Dispose();
            return null;
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            return null;
        }
    }

    public void WriteRoot(X509Certificate2 root) => WriteCertificate(RootFile, root);

    public void WriteServer(X509Certificate2 server) => WriteCertificate(ServerFile, server);

    /// <summary>Restricts the folder and its files to the user, also after they were copied back from a backup.</summary>
    public void Protect()
    {
        if(!Directory.Exists(Folder)) return;

        if(OperatingSystem.IsWindows())
        {
            ProtectOnWindows();
            return;
        }

        File.SetUnixFileMode(Folder, UserOnly | UnixFileMode.UserExecute);
        foreach (string file in Directory.GetFiles(Folder)) File.SetUnixFileMode(file, UserOnly);
    }

    private static bool IsUnreadable(Exception exception) => exception is IOException or UnauthorizedAccessException or CryptographicException or ArgumentException;

    private static X509Certificate2? ReadCertificate(string file)
    {
        if(!File.Exists(file)) return null;

        string text = File.ReadAllText(file);
        return X509Certificate2.CreateFromPem(text, text);
    }

    private static bool IsSignedBy(X509Certificate2 certificate, X509Certificate2 root)
    {
        using X509Chain chain = new();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.IgnoreNotTimeValid;
        return chain.Build(certificate);
    }

    private void WriteCertificate(string file, X509Certificate2 certificate)
    {
        using ECDsa key = certificate.GetECDsaPrivateKey() ?? throw new InvalidOperationException("The certificate has no private key.");
        Write(file, $"{certificate.ExportCertificatePem()}\n{key.ExportPkcs8PrivateKeyPem()}\n");
    }

    private void Write(string file, string text)
    {
        Directory.CreateDirectory(Folder);

        // Before the first secret is written.
        Protect();
        string temporary = $"{file}.tmp";
        FileStreamOptions options = new() { Mode = FileMode.Create, Access = FileAccess.Write };
        if(!OperatingSystem.IsWindows()) options.UnixCreateMode = UserOnly;
        using (FileStream stream = new(temporary, options))
        {
            stream.Write(Encoding.UTF8.GetBytes(text));
            stream.Flush(flushToDisk: true);
        }

        FileRetry.Run(() => File.Move(temporary, file, overwrite: true));
    }

    [SupportedOSPlatform("windows")]
    private void ProtectOnWindows()
    {
        using WindowsIdentity user = WindowsIdentity.GetCurrent();
        DirectorySecurity security = new();
        security.SetAccessRuleProtection(true, false);
        foreach (SecurityIdentifier account in new[] { user.User!, new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null) })
        {
            security.AddAccessRule(new FileSystemAccessRule(account, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        }

        new DirectoryInfo(Folder).SetAccessControl(security);
        foreach (FileInfo file in new DirectoryInfo(Folder).GetFiles())
        {
            // Without own rules, only those of the folder apply.
            FileSecurity inherited = new();
            inherited.SetAccessRuleProtection(false, false);
            file.SetAccessControl(inherited);
        }
    }
}
