using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class DocumentManagerApi(IDocumentManagerApi api) : IDocumentManager
{
    public Task<PdfFileResult> CreateStockList() => Request(api.CreateStockList);

    public Task<PdfFileResult> CreateCountList() => Request(api.CreateCountList);

    public Task<PdfFileResult> CreateOrder(EntityId orderId) => Request(() => api.CreateOrder(orderId));

    public Task<PdfFileResult> CreateOrders() => Request(api.CreateOrders);

    private static async Task<PdfFileResult> Request(Func<Task<PdfFile>> request)
    {
        try
        {
            return await request().ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    private static async Task<ErrorMessage> ReadError(ApiException error)
        => await error.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("PDF-Download", error.Message);
}
