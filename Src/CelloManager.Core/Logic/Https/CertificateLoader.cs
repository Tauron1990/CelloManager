using System.Collections.Immutable;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ColloManager.Services.Logic.Https;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Https;

/// <summary>
///     Loads the certificate of CelloManager or that of an own file and keeps it up to date. Not thread-safe. A replaced
///     certificate is not disposed, because connections may still use it.
/// </summary>
internal sealed class CertificateLoader(HttpsFiles files, HttpsEnvironment environment, TimeProvider timeProvider, ILogger logger) : IDisposable
{
    private readonly TlsKeyStore _keyStore = new(files.Folder);

    private LoadedCertificate? _previous;
    private string? _fingerprint;

    /// <summary>A certificate that ends within this time is renewed or announced.</summary>
    public static TimeSpan WarningTime { get; } = TimeSpan.FromDays(30);

    /// <param name="settings">The settings that apply.</param>
    /// <param name="isNew">Whether the settings have changed, so that the previous certificate must not be used any longer.</param>
    /// <exception cref="HttpsException">There is no usable certificate, and no previous one either.</exception>
    public LoadedCertificate Load(StoredHttpsSettings settings, bool isNew)
    {
        if(isNew) (_previous, _fingerprint) = (null, null);

        try
        {
            _previous = settings.CertificateFile is null ? LoadGenerated(settings) : LoadOwn(settings);
        }
        catch (HttpsException exception) when (_previous is not null)
        {
            _previous = _previous with { Problem = $"{exception.Message} Bis zum nächsten Neustart gilt das bisherige Zertifikat." };
        }

        return _previous;
    }

    /// <summary>Replaces the root certificate. The certificate of the server follows with the next loading.</summary>
    public void CreateRoot()
    {
        using X509Certificate2 root = CertificateAuthority.CreateRoot(environment.Names[0], environment.Names, timeProvider.GetUtcNow());
        try
        {
            files.WriteRoot(root);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new HttpsException($"Der Ordner „{files.Folder}“ lässt sich nicht beschreiben.", innerException: exception);
        }

        logger.LogInformation(new EventId(15001, "RootCertificateCreated"), "The root certificate {Fingerprint} was created", root.GetCertHashString());
    }

    public void Dispose() => _keyStore.Dispose();

    private LoadedCertificate LoadGenerated(StoredHttpsSettings settings)
    {
        if(settings.KeyFile is not null) throw new HttpsException("Zur Schlüsseldatei fehlt die Zertifikatsdatei.", HttpsField.CertificateFile);

        if(!files.HasCertificates) CreateRoot();

        using X509Certificate2 root = files.ReadRoot() ?? throw new HttpsException("Das Stammzertifikat fehlt.");
        X509Certificate2 server = GetServer(root, out string? problem);
        return CreateResult(server, root, problem);
    }

    private X509Certificate2 GetServer(X509Certificate2 root, out string? problem)
    {
        problem = null;
        DateTimeOffset now = timeProvider.GetUtcNow();
        ImmutableList<string> names = [.. CertificateAuthority.NormalizeNames(environment.Names).Where(name => CertificateAuthority.Covers(root, name))];
        List<IPAddress> addresses = [.. environment.GetAddresses().Where(PrivateNetworks.Contains).Append(IPAddress.Loopback).Append(IPAddress.IPv6Loopback).Distinct()];
        X509Certificate2? existing = files.ReadServer(root);
        if(root.End <= now) return existing ?? throw new HttpsException("Das Stammzertifikat ist abgelaufen.");

        if(existing is not null && !NeedsRenewal(existing, root, names, addresses, now)) return existing;

        X509Certificate2 renewed = CertificateAuthority.CreateServer(root, names, addresses, now);
        try
        {
            files.WriteServer(renewed);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            renewed.Dispose();
            string text = $"Das Zertifikat ließ sich nicht erneuern. Bitte prüfen, ob der Ordner „{files.Folder}“ beschreibbar ist.";
            if(existing is null) throw new HttpsException(text, innerException: exception);

            problem = text;
            return existing;
        }

        existing?.Dispose();
        logger.LogInformation(new EventId(15002, "ServerCertificateRenewed"), "The certificate of the server was created and is valid until {End}", renewed.End);
        return renewed;
    }

    private static bool NeedsRenewal(X509Certificate2 server, X509Certificate2 root, ImmutableList<string> names, List<IPAddress> addresses, DateTimeOffset now)
    {
        if(server.End - now <= WarningTime && CertificateAuthority.GetServerEnd(root, now) > server.End.AddDays(1)) return true;

        // The clock was wrong when the certificate was created.
        if(server.Start > now && root.Start <= now) return true;

        X509SubjectAlternativeNameExtension? alternatives = server.Extensions.OfType<X509SubjectAlternativeNameExtension>().FirstOrDefault();
        return alternatives is null
            || names.Except(alternatives.EnumerateDnsNames(), StringComparer.OrdinalIgnoreCase).Any()
            || addresses.Except(alternatives.EnumerateIPAddresses()).Any();
    }

    private LoadedCertificate CreateResult(X509Certificate2 server, X509Certificate2 root, string? problem)
    {
        bool isKnown = _previous is not null && HasSameData(_previous.Tls.Certificate, server);
        TlsCertificate tls = isKnown ? _previous!.Tls : TlsCertificate.Create(_keyStore.Prepare(server), []);
        X509Certificate2 publicRoot = _previous?.Root is { } previousRoot && HasSameData(previousRoot, root) ? previousRoot : X509CertificateLoader.LoadCertificate(root.RawData);
        ImmutableList<string> uncovered = [.. environment.Names.Where(name => CertificateAuthority.ToAscii(name) is { } ascii && !CertificateAuthority.Covers(root, ascii)).Distinct(StringComparer.OrdinalIgnoreCase)];
        HttpsCertificate info = new(IsGenerated: true, server.End, root.GetCertHashString(), root.GetCertHashString(HashAlgorithmName.SHA256), uncovered);

        // On other systems the prepared certificate is the same object.
        if(!ReferenceEquals(tls.Certificate, server)) server.Dispose();
        return new LoadedCertificate(tls, KeepEqual(info), publicRoot, problem);
    }

    private LoadedCertificate LoadOwn(StoredHttpsSettings settings)
    {
        // Before reading, so that a file that is replaced meanwhile is read again with the next check.
        string fingerprint = ServerCertificate.GetFingerprint(settings);
        if(_previous is not null && string.Equals(fingerprint, _fingerprint, StringComparison.Ordinal)) return _previous;

        _fingerprint = fingerprint;
        try
        {
            return ReadOwn(settings);
        }
        catch (Exception exception) when (exception is not HttpsException { InnerException: null })
        {
            // The content is not to blame, so the same file may be usable with the next check.
            _fingerprint = null;
            throw;
        }
    }

    private LoadedCertificate ReadOwn(StoredHttpsSettings settings)
    {
        ServerCertificate own = ServerCertificate.Read(settings);
        DateTimeOffset now = timeProvider.GetUtcNow();
        if(own.Certificate.End <= now && _previous?.Tls.Certificate.End > now)
        {
            own.Certificate.Dispose();
            throw new HttpsException("Das neue Zertifikat ist abgelaufen.", HttpsField.CertificateFile);
        }

        TlsCertificate tls = TlsCertificate.Create(_keyStore.Prepare(own.Certificate), own.Intermediates);
        string computer = environment.Names[0];
        HttpsCertificate info = new(IsGenerated: false, tls.Certificate.End, RootSha1: null, RootSha256: null, CertificateAuthority.IsValidFor(tls.Certificate, computer) ? [] : [computer]);
        if(!ReferenceEquals(tls.Certificate, own.Certificate)) own.Certificate.Dispose();
        return new LoadedCertificate(tls, KeepEqual(info), Root: null, Problem: null);
    }

    // Lists are compared by reference, so an equal state would otherwise be published again and again.
    private HttpsCertificate KeepEqual(HttpsCertificate info)
        => _previous is { Info: var previous } && info.UncoveredNames.SequenceEqual(previous.UncoveredNames, StringComparer.Ordinal) && info with { UncoveredNames = previous.UncoveredNames } == previous
            ? previous
            : info;

    private static bool HasSameData(X509Certificate2 first, X509Certificate2 second) => first.RawDataMemory.Span.SequenceEqual(second.RawDataMemory.Span);
}
