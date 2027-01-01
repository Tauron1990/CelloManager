using System.Collections.Immutable;
using System.Net;
using System.Net.NetworkInformation;

namespace CelloManager.Core.Logic.Https;

/// <summary>The addresses that are never used on the internet.</summary>
public static class PrivateNetworks
{
    public static ImmutableArray<IPNetwork> All { get; } =
    [
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("fc00::/7"),
        IPNetwork.Parse("fe80::/10"),
        IPNetwork.Parse("::1/128"),
    ];

    public static bool Contains(IPAddress address) => All.Any(network => network.Contains(address));

    /// <summary>Returns the current addresses of this computer without their scope, which certificates do not know.</summary>
    public static IReadOnlyList<IPAddress> GetOwnAddresses()
    {
        try
        {
            return
            [
                .. NetworkInterface.GetAllNetworkInterfaces()
                                   .Where(network => network.OperationalStatus == OperationalStatus.Up)
                                   .SelectMany(network => network.GetIPProperties().UnicastAddresses)
                                   .Select(information => new IPAddress(information.Address.GetAddressBytes()))
                                   .Distinct(),
            ];
        }
        catch (NetworkInformationException)
        {
            // An interface can disappear meanwhile. The next check asks again, and a missing address changes nothing.
            return [];
        }
    }
}
