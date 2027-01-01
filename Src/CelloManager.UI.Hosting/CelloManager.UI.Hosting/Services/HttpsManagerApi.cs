using System.Text;
using CelloManager.Core.Logic.Https;
using ColloManager.Services.Logic.Https;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class HttpsManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/https-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(MapEndpoints);
            });
    }

    private static void MapEndpoints(IEndpointRouteBuilder api)
    {
        api.MapMethods("/root-certificate", [HttpMethods.Get, HttpMethods.Head], GetRootCertificate);
        api.MapPut("/turn-on", TurnOn);
        api.MapPut("/turn-off", TurnOff);
        api.MapPut("/allow-http/{isAllowed:bool}", SetAllowHttp);
        api.MapPost("/create-root-certificate", CreateRootCertificate);
    }

    // Only the public part is known here.
    private static Results<FileContentHttpResult, NotFound> GetRootCertificate([FromServices] HttpsServer server)
        => server.RootCertificate is { } root
            ? TypedResults.File(Encoding.ASCII.GetBytes($"{root.ExportCertificatePem()}\n"), "application/x-x509-ca-cert", HttpsGuide.RootCertificateName)
            : TypedResults.NotFound();

    private static async Task<JsonHttpResult<HttpsResult>> TurnOn([FromServices] IHttpsManager manager, [FromBody] HttpsInput input)
        => ToResponse(await manager.TurnOn(input).ConfigureAwait(false));

    private static async Task<JsonHttpResult<HttpsResult>> TurnOff([FromServices] IHttpsManager manager)
        => ToResponse(await manager.TurnOff().ConfigureAwait(false));

    private static async Task<JsonHttpResult<HttpsResult>> SetAllowHttp([FromServices] IHttpsManager manager, bool isAllowed)
        => ToResponse(await manager.SetAllowHttp(isAllowed).ConfigureAwait(false));

    private static async Task<JsonHttpResult<HttpsResult>> CreateRootCertificate([FromServices] IHttpsManager manager)
        => ToResponse(await manager.CreateRootCertificate().ConfigureAwait(false));

    private static JsonHttpResult<HttpsResult> ToResponse(HttpsResult result)
        => TypedResults.Json(
            result,
            statusCode: result.Outcome switch
            {
                HttpsOutcome.Done => StatusCodes.Status200OK,
                HttpsOutcome.Forbidden => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status422UnprocessableEntity,
            });
}
