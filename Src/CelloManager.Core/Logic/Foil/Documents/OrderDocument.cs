using ColloManager.Services;
using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Shows orders, each on a page of its own and the newest first.</summary>
public static class OrderDocument
{
    public static Document Create(IReadOnlyCollection<PendingOrder> orders, TimeZoneInfo timeZone)
        => GermanFormat.Run(() => Build(orders, timeZone));

    private static Document Build(IReadOnlyCollection<PendingOrder> orders, TimeZoneInfo timeZone)
    {
        Document document = DocumentLayout.CreateDocument(orders.Count == 1 ? "Bestellung" : "Bestellungen");
        foreach (PendingOrder order in orders.OrderByDescending(order => order.Time))
        {
            AddOrder(document, order, TimeZoneInfo.ConvertTime(order.Time, timeZone));
        }

        return document;
    }

    private static void AddOrder(Document document, PendingOrder order, DateTimeOffset time)
    {
        Section section = DocumentLayout.AddPage(document, $"Bestellung vom {GermanFormat.Time(time)}");
        foreach (OrderedSpoolList category in order.Spools.OrderBy(list => list.Category, ReadySpoolSorter.CategorySorter))
        {
            Table table = DocumentLayout.AddTable(section, category.Category.Value, ("Name", 14), ("Menge", 3));
            foreach (OrderedSpool foil in category.Spools.OrderBy(spool => spool.Name, ReadySpoolSorter.NameSorter))
            {
                DocumentLayout.AddRow(table, foil.Name.Value, GermanFormat.Number(foil.Amount.Value));
            }
        }

        DocumentLayout.AddTotal(section, GermanFormat.Total(order.Spools.SelectMany(list => list.Spools).Sum(spool => spool.Amount.Value)));
    }
}
