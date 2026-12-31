using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Creates PDFs from the current foils and orders. Nothing is stored or changed.</summary>
public sealed class DocumentManager(SpoolRepository repository, TimeProvider timeProvider, ILogger<DocumentManager> logger) : IDocumentManager
{
    public Task<PdfFileResult> CreateStockList() => throw new NotImplementedException();

    public Task<PdfFileResult> CreateCountList() => throw new NotImplementedException();

    public Task<PdfFileResult> CreateOrder(EntityId orderId) => throw new NotImplementedException();

    public Task<PdfFileResult> CreateOrders() => throw new NotImplementedException();
}
