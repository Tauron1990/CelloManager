using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IDocumentManagerApi
{
    [Get("/stock-list")]
    Task<PdfFile> CreateStockList();

    [Get("/count-list")]
    Task<PdfFile> CreateCountList();

    [Get("/order/{orderId}")]
    Task<PdfFile> CreateOrder(EntityId orderId);

    [Get("/orders")]
    Task<PdfFile> CreateOrders();
}
