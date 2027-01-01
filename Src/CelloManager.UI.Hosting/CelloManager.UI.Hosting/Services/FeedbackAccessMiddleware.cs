namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     Determines for every request whether it comes from the PC of the server. Must run before the forwarded headers are
///     applied, because these replace the address of the connection by one that the client has chosen.
/// </summary>
public sealed class FeedbackAccessMiddleware(RequestDelegate next, ContainerEnvironment environment)
{
    public Task InvokeAsync(HttpContext context)
    {
        FeedbackAccessSource.Set(context, ServerPcDetector.Detect(context, environment));
        return next(context);
    }
}
