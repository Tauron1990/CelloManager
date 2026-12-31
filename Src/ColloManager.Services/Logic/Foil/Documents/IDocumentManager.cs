using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Foil.Documents;

/// <summary>Creates PDFs from the stored data without changing it. Without data for a PDF the result is the reason.</summary>
public interface IDocumentManager
{
    /// <summary>All foils with their stock.</summary>
    Task<PdfFileResult> CreateStockList();

    /// <summary>All foils with their stock and an empty column for the counted amount.</summary>
    Task<PdfFileResult> CreateCountList();

    /// <summary>One open order.</summary>
    Task<PdfFileResult> CreateOrder(EntityId orderId);

    /// <summary>All open orders in one file, the newest first.</summary>
    Task<PdfFileResult> CreateOrders();
}
