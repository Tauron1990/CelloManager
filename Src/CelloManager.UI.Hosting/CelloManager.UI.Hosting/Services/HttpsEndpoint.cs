using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using CelloManager.Core.Logic.Https;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;

namespace CelloManager.UI.Hosting.Services;

/// <summary>Adds the port for HTTPS to the addresses of the web server. Without HTTPS nothing is changed.</summary>
public static class HttpsEndpoint
{
    private const string Endpoints = "Kestrel:Endpoints";
    private const string EveryAddress = "*";
    private const string Localhost = "localhost";

    /// <summary>Returns the ports for HTTP.</summary>
    public static IReadOnlyCollection<int> GetPorts(IConfiguration configuration) => [.. GetAddresses(configuration).Select(address => address.Port).Distinct()];

    /// <summary>Returns the addresses for HTTPS. They are reachable from where the addresses for HTTP are.</summary>
    public static IReadOnlyList<string> CreateUrls(IConfiguration configuration, int port)
    {
        HashSet<string> hosts = new(GetAddresses(configuration).Select(address => NormalizeHost(address.Host)), StringComparer.OrdinalIgnoreCase);
        if(hosts.Contains(EveryAddress)) return [$"https://{EveryAddress}:{port}"];

        // The web server would otherwise open the same port twice.
        if(hosts.Contains($"{IPAddress.Any}"))
        {
            hosts.RemoveWhere(host => IsLoopback(host) || (IPAddress.TryParse(host, out IPAddress? address) && address.AddressFamily == AddressFamily.InterNetwork && !address.Equals(IPAddress.Any)));
        }
        else if(hosts.Contains(Localhost))
        {
            hosts.RemoveWhere(host => IsLoopback(host) && !host.Equals(Localhost, StringComparison.OrdinalIgnoreCase));
        }

        return [.. hosts.Select(host => $"https://{host}:{port}")];
    }

    /// <summary>Offers HTTPS. Returns the reason if the port is already used for HTTP; nothing is changed then.</summary>
    public static string? Add(WebApplicationBuilder builder, int port)
    {
        if(GetPorts(builder.Configuration).Contains(port)) return $"Der Port {port} wird bereits für HTTP verwendet.";

        IReadOnlyList<string> urls = CreateUrls(builder.Configuration, port);
        if(builder.Configuration.GetSection(Endpoints).GetChildren().Any())
        {
            // These replace all other addresses.
            for (int index = 0; index < urls.Count; index++) builder.Configuration[$"{Endpoints}:CelloManagerHttps{index}:Url"] = urls[index];
        }
        else
        {
            builder.WebHost.UseUrls([.. GetUrls(builder.Configuration), .. urls]);
        }

        builder.Services.AddSingleton<IConnectionListenerFactory>(provider => ActivatorUtilities.CreateInstance<HttpsListenerFactory>(provider));
        builder.Services.AddOptions<KestrelServerOptions>().Configure<HttpsServer>((options, server) => options.ConfigureEndpointDefaults(listen => Configure(listen, server, port)));
        return null;
    }

    private static void Configure(ListenOptions listen, HttpsServer server, int port)
    {
        if(listen.IPEndPoint?.Port != port) return;

        listen.Protocols = HttpProtocols.Http1AndHttp2;
        listen.UseHttps(new TlsHandshakeCallbackOptions { OnConnection = _ => ValueTask.FromResult(CreateOptions(server.Certificate)) });
    }

    private static SslServerAuthenticationOptions CreateOptions(TlsCertificate? certificate)
        => new() { ServerCertificateContext = certificate?.Chain ?? throw new AuthenticationException("There is no usable certificate.") };

    // Sockets and pipes are not reachable from other computers.
    private static IEnumerable<BindingAddress> GetAddresses(IConfiguration configuration)
        => GetUrls(configuration).Select(Parse).OfType<BindingAddress>().Where(address => !address.IsUnixPipe && !address.IsNamedPipe);

    private static BindingAddress? Parse(string url)
    {
        try
        {
            return BindingAddress.Parse(url);
        }
        catch (FormatException)
        {
            // The web server itself reports an invalid address.
            return null;
        }
    }

    /// <summary>Returns the addresses in the order in which the web server looks for them.</summary>
    private static IReadOnlyList<string> GetUrls(IConfiguration configuration)
    {
        string[] endpoints = [.. configuration.GetSection(Endpoints).GetChildren().Select(endpoint => endpoint["Url"]).OfType<string>()];
        if(endpoints.Length > 0) return endpoints;

        string[] urls = Split(configuration[WebHostDefaults.ServerUrlsKey]);
        if(urls.Length > 0) return urls;

        string[] ports =
        [
            .. Split(configuration[WebHostDefaults.HttpPortsKey]).Select(port => $"http://*:{port}"),
            .. Split(configuration[WebHostDefaults.HttpsPortsKey]).Select(port => $"https://*:{port}"),
        ];
        return ports.Length > 0 ? ports : ["http://localhost:5000"];
    }

    private static string[] Split(string? values) => values?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

    // The web server listens on all addresses for a name that it does not know.
    private static string NormalizeHost(string host)
    {
        if(host.Equals(Localhost, StringComparison.OrdinalIgnoreCase)) return Localhost;

        return IPAddress.TryParse(host, out IPAddress? address) && !address.Equals(IPAddress.IPv6Any) ? host : EveryAddress;
    }

    private static bool IsLoopback(string host) => host.Equals(Localhost, StringComparison.OrdinalIgnoreCase) || (IPAddress.TryParse(host, out IPAddress? address) && IPAddress.IsLoopback(address));
}
