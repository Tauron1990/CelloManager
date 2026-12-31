using System.Globalization;
using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;
using MigraDoc.DocumentObjectModel;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Creates PDFs from the current foils and orders. Nothing is stored or changed.</summary>
public sealed class DocumentManager(SpoolRepository repository, TimeProvider timeProvider, ILogger<DocumentManager> logger) : IDocumentManager
{
    private const string ErrorName = "PDF-Download";

    public Task<PdfFileResult> CreateStockList() => CreateFoilList("Folienbestand", false);

    public Task<PdfFileResult> CreateCountList() => CreateFoilList("Inventurliste", true);

    public async Task<PdfFileResult> CreateOrder(EntityId orderId)
    {
        Optional<PendingOrder> order = repository.LookUpOrder(orderId);
        if(!order.HasValue)
        {
            return Reject("Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.");
        }

        DateTimeOffset time = TimeZoneInfo.ConvertTime(order.Value.Time, timeProvider.LocalTimeZone);
        string name = $"Bestellung-{time.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture)}.pdf";
        return await CreateFile(name, OrderDocument.Create([order.Value], timeProvider.LocalTimeZone)).ConfigureAwait(false);
    }

    public async Task<PdfFileResult> CreateOrders()
    {
        // Only the data is taken inside the callback, because it blocks every booking.
        PendingOrder[] orders = await repository.Read((_, orders) => orders.ToArray()).ConfigureAwait(false);
        if(orders.Length == 0)
        {
            return Reject("Es gibt keine offenen Bestellungen.");
        }

        string name = DatedName("Bestellungen", timeProvider.GetLocalNow());
        return await CreateFile(name, OrderDocument.Create(orders, timeProvider.LocalTimeZone)).ConfigureAwait(false);
    }

    private async Task<PdfFileResult> CreateFoilList(string prefix, bool forCounting)
    {
        SpoolData[] foils = await repository.Read((spools, _) => spools.ToArray()).ConfigureAwait(false);
        if(foils.Length == 0)
        {
            return Reject("Es gibt keine Folien.");
        }

        // Heading and file name must show the same time.
        DateTimeOffset created = timeProvider.GetLocalNow();
        return await CreateFile(DatedName(prefix, created), FoilListDocument.Create(foils, created, forCounting)).ConfigureAwait(false);
    }

    private async Task<PdfFileResult> CreateFile(string name, Document document)
    {
        byte[] content = await PdfRenderer.Render(document).ConfigureAwait(false);
        logger.LogInformation(new EventId(8000, "PdfCreated"), "The file {FileName} with {Size} bytes was created", name, content.Length);
        return new PdfFile(name, content);
    }

    private ErrorMessage Reject(string reason)
    {
        logger.LogDebug(new EventId(8001, "PdfRejected"), "No PDF was created: {Reason}", reason);
        return new ErrorMessage(ErrorName, reason);
    }

    // Other calendars would change the year.
    private static string DatedName(string prefix, DateTimeOffset time)
        => $"{prefix}-{time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.pdf";
}
