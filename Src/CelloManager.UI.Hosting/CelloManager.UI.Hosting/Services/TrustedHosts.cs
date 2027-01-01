using System.Net;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Decides which Host header values are answered. With DNS rebinding a foreign website lets its own name point to this
///     server and becomes same-origin that way, so arbitrary names must not be accepted. IP addresses are safe because
///     rebinding always needs a name.
/// </summary>
public sealed class TrustedHosts
{
    private readonly HashSet<string> _names;

    /// <param name="additionalNames">
    ///     Host names without scheme and port that are accepted besides localhost and the machine
    ///     name.
    /// </param>
    public TrustedHosts(IEnumerable<string?>? additionalNames = null)
    {
        string machineName = Dns.GetHostName();
        _names =
        [
            with(StringComparer.OrdinalIgnoreCase),
            Environment.MachineName,
            machineName,
            $"{machineName}.local",
            "localhost",
        ];

        foreach (string? name in additionalNames ?? [])
        {
            if(!string.IsNullOrWhiteSpace(name))
            {
                _names.Add(Validate(name.Trim()));
            }
        }
    }

    /// <summary>All accepted names, beginning with that of the computer. The set keeps this order, because nothing is ever removed.</summary>
    public IEnumerable<string> Names => _names;

    public bool IsTrusted(HostString host)
        => host.HasValue && (_names.Contains(host.Host) || IPAddress.TryParse(host.Host, out _));

    private static string Validate(string name)
        => Uri.CheckHostName(name) != UriHostNameType.Unknown
            ? name
            : throw new ArgumentException($"The trusted host '{name}' must be a host name without scheme, port or wildcard.", nameof(name));
}