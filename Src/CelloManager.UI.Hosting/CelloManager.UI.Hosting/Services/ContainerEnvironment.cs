namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Whether the server runs in a container. There the connections of other computers can come from the address of the
///     container itself, so the PC of the server cannot be recognized.
/// </summary>
public sealed record ContainerEnvironment(bool IsContainer)
{
    public static ContainerEnvironment Detect()
        => new(
            string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase)
         || File.Exists("/.dockerenv")
         || File.Exists("/run/.containerenv"));
}
