using System.Globalization;
using CelloManager.UI.Hosting.Client;
using CelloManager.UI.Hosting.Components;
using ColloManager.Services;
using Microsoft.AspNetCore.Localization;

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
                app.UseWhen(IsCircuit, circuit => circuit.UseRequestLocalization(CreateLocalization()));
                app.UseRouting();
                app.UseAntiforgery();
                app.UseEndpoints(endpoints => endpoints.MapRazorComponents<App>()
                                                       .AddInteractiveServerRenderMode(options => options.ContentSecurityFrameAncestorsPolicy = null) // Set for all responses by CrossSiteProtectionMiddleware.
                                                       .AddInteractiveWebAssemblyRenderMode());
            });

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

    // Numbers and dates follow the language of the browser, also while the user interface runs on the server.
    private static RequestLocalizationOptions CreateLocalization()
    {
        CultureInfo[] cultures = [.. CultureInfo.GetCultures(CultureTypes.AllCultures).Where(culture => !culture.Equals(CultureInfo.InvariantCulture))];
        return new RequestLocalizationOptions
               {
                   DefaultRequestCulture = new RequestCulture(CultureInfo.CurrentCulture),
                   SupportedCultures = cultures,
                   SupportedUICultures = cultures,
                   RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()],
               };
    }
}
