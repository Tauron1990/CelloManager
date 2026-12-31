using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class DocumentManagerApi : IDocumentManager
{
    public Task<PdfFileResult> CreateStockList() => throw new NotImplementedException();

    public Task<PdfFileResult> CreateCountList() => throw new NotImplementedException();

    public Task<PdfFileResult> CreateOrder(EntityId orderId) => throw new NotImplementedException();

    public Task<PdfFileResult> CreateOrders() => throw new NotImplementedException();
}
