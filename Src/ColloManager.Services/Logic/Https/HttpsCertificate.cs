using System.Collections.Immutable;

namespace ColloManager.Services.Logic.Https;

/// <param name="IsGenerated">Whether CelloManager has created it; otherwise it is an own file.</param>
/// <param name="ExpiresAt">End of its validity in UTC.</param>
/// <param name="RootSha1">Fingerprint of the root certificate as Windows shows it, in hexadecimal digits; null for an own file.</param>
/// <param name="RootSha256">Fingerprint of the root certificate as Firefox and Android show it; null for an own file.</param>
/// <param name="UncoveredNames">Names of the server for which the certificate is not valid. For an own file only the computer name.</param>
public sealed record HttpsCertificate(
    bool IsGenerated,
    DateTimeOffset ExpiresAt,
    string? RootSha1,
    string? RootSha256,
    ImmutableList<string> UncoveredNames);
