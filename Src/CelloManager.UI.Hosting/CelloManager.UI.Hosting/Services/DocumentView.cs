using System.Text;
using System.Text.Encodings.Web;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace CelloManager.UI.Hosting.Services;

/// <summary>
///     The addresses that a browser opens itself: they show a PDF, or a page that explains why there is none. They only
///     read data.
/// </summary>
public static class DocumentView
{
    private const string Title = "Das PDF ist nicht verfügbar";
    private const string NotCreated = "Das PDF konnte nicht erstellt werden. Laden Sie die Seite neu, um es noch einmal zu versuchen.";

    public static void MapEndpoints(IEndpointRouteBuilder api)
    {
        api.MapGet("/view/stock-list", (HttpContext context, [FromServices] IDocumentManager manager) => Show(context, manager.CreateStockList));
        api.MapGet("/view/count-list", (HttpContext context, [FromServices] IDocumentManager manager) => Show(context, manager.CreateCountList));
        api.MapGet(
            "/view/order/{orderId}",
            (HttpContext context, [FromServices] IDocumentManager manager, [FromRoute] EntityId orderId) => Show(context, () => manager.CreateOrder(orderId)));
        api.MapGet("/view/orders", (HttpContext context, [FromServices] IDocumentManager manager) => Show(context, manager.CreateOrders));
    }

    private static async Task<IResult> Show(HttpContext context, Func<Task<PdfFileResult>> create)
    {
        // Reloading the tab must always ask the server.
        context.Response.Headers.CacheControl = "no-store";
        try
        {
            return await create().ConfigureAwait(false) switch
            {
                PdfFile file => ShowFile(context.Response, file),
                ErrorMessage error => ShowText(error.Message, StatusCodes.Status404NotFound),
            };
        }
        catch (Exception error)
        {
            // The general handler would answer with JSON.
            context.RequestServices.GetRequiredService<ILoggerFactory>()
                   .CreateLogger(typeof(DocumentView))
                   .LogError(new EventId(8002, "PdfViewFailed"), error, "The PDF for {Path} could not be created", context.Request.Path);
            return ShowText(NotCreated, StatusCodes.Status500InternalServerError);
        }
    }

    private static IResult ShowFile(HttpResponse response, PdfFile file)
    {
        // The viewer of the browser proposes this name for saving.
        ContentDispositionHeaderValue disposition = new("inline");
        disposition.SetHttpFileName(file.Name);
        response.Headers.ContentDisposition = disposition.ToString();
        return TypedResults.Bytes(file.Content, "application/pdf");
    }

    private static IResult ShowText(string text, int statusCode)
        => TypedResults.Text(NoticePage.Create(Title, $"<p>{HtmlEncoder.Default.Encode(text)}</p>\n"), "text/html", Encoding.UTF8, statusCode);
}
