using CelloManager.UI.Hosting.Client;
using CelloManager.UI.Hosting.Components;
using ColloManager.Services;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Http.Connections;

namespace CelloManager.UI.Hosting;

/// <summary>
///     Delivers the user interface. On the first visit it runs on the server, so that nobody waits for the download of
///     WebAssembly; from the next visit on it runs in the browser.
/// </summary>
public static class ClientApplication
{
    private const string CircuitPath = "/_blazor";

    // A pasted import arrives as one message. The default of 32 KB would end the connection.
    private const long MaxMessageSize = 16 * 1024 * 1024;

    public static void AddClientApplication(this IServiceCollection services)
    {
        services.AddRazorComponents()
                .AddInteractiveServerComponents()
                .AddHubOptions(options => options.MaximumReceiveMessageSize = MaxMessageSize)
                .AddInteractiveWebAssemblyComponents();

        UITheming.Register(services);
        CelloManagerUI.Register(services);

        // One per browser: its messages must not appear in the others.
        services.AddScoped<ErrorDispatcher>();
    }

    /// <summary>Handles everything that no file and no other endpoint has answered.</summary>
    public static void UseClientApplication(this WebApplication application)
        => application.MapWhen(
            context => context.GetEndpoint() is null,
            app =>
            {
                app.Use(RejectOtherRequests);
                app.UseRouting();
                app.UseAntiforgery();
                app.UseEndpoints(endpoints => endpoints.MapRazorComponents<App>()
                                                       .AddInteractiveServerRenderMode(ConfigureCircuits)
                                                       .AddInteractiveWebAssemblyRenderMode());
            });

    private static void ConfigureCircuits(ServerComponentsEndpointOptions options)
    {
        // Set for all responses by CrossSiteProtectionMiddleware.
        options.ContentSecurityFrameAncestorsPolicy = null;

        // The user of a circuit tells whether it belongs to the PC of the server. Long polling would take the user of every poll,
        // which is a plain GET that any website can make the browser on that PC send. The origin of a WebSocket is checked.
        options.ConfigureConnection = connection =>
                                      {
                                          connection.Transports = HttpTransportType.WebSockets;
                                          connection.EnableAuthenticationRefresh = false;
                                      };
    }

    private static bool IsCircuit(HttpContext context) => context.Request.Path.StartsWithSegments(CircuitPath, StringComparison.OrdinalIgnoreCase);

    private static Task RejectOtherRequests(HttpContext context, RequestDelegate next)
    {
        if(context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        || context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        if(!IsCircuit(context) && !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            context.Response.Headers.Append("Allow", "GET, HEAD");
            return Task.CompletedTask;
        }

        return next(context);
    }
}
