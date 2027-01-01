using ColloManager.Services.Logic.Feedback;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Recognizes requests that come from the computer of the server itself. Only the addresses of the connection count.
///     Headers can only take the permission away, never grant it, because every client can send them.
/// </summary>
public static class ServerPcDetector
{
    public static FeedbackAccess Detect(HttpContext context, ContainerEnvironment environment) => throw new NotImplementedException();
}
