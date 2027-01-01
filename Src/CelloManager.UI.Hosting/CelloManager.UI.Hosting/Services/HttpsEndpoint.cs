namespace CelloManager.UI.Hosting.Services;

/// <summary>Adds the port for HTTPS to the addresses of the web server. Without HTTPS nothing is changed.</summary>
public static class HttpsEndpoint
{
    /// <summary>Returns the ports for HTTP.</summary>
    public static IReadOnlyCollection<int> GetPorts(IConfiguration configuration) => throw new NotImplementedException();

    /// <summary>Returns the addresses for HTTPS. They are reachable from where the addresses for HTTP are.</summary>
    public static IReadOnlyList<string> CreateUrls(IConfiguration configuration, int port) => throw new NotImplementedException();
}
