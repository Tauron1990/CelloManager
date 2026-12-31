using ColloManager.Services;
using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Lists the stock of all foils, on request with an empty column for counting.</summary>
public static class FoilListDocument
{
    public static Document Create(IReadOnlyCollection<SpoolData> foils, DateTimeOffset created, bool forCounting)
        => GermanFormat.Run(() => Build(foils, created, forCounting));

    private static Document Build(IReadOnlyCollection<SpoolData> foils, DateTimeOffset created, bool forCounting)
    {
        string title = forCounting ? "Inventurliste" : "Folienbestand";
        Document document = DocumentLayout.CreateDocument(title);
        Section section = DocumentLayout.AddPage(document, title, $"Stand: {GermanFormat.Time(created)}");
        foreach (IGrouping<SpoolCategory, SpoolData> category in foils.GroupBy(foil => foil.Category).OrderBy(group => group.Key, ReadySpoolSorter.CategorySorter))
        {
            AddCategory(section, category, forCounting);
        }

        DocumentLayout.AddTotal(section, GermanFormat.Total(foils.Sum(foil => foil.Amount.Value)));
        return document;
    }

    private static void AddCategory(Section section, IGrouping<SpoolCategory, SpoolData> category, bool forCounting)
    {
        (string, double)[] columns = forCounting
            ? [("Name", 8.5), ("Anzahl", 2.5), ("Benötigt", 2.5), ("Gezählt", 3.5)]
            : [("Name", 11), ("Anzahl", 3), ("Benötigt", 3)];
        Table table = DocumentLayout.AddTable(section, category.Key.Value, columns);
        foreach (SpoolData foil in category.OrderBy(foil => foil.Name, ReadySpoolSorter.NameSorter))
        {
            string needed = foil.NeedAmount == SpoolAmount.NotSet ? "–" : GermanFormat.Number(foil.NeedAmount.Value);
            Row row = DocumentLayout.AddRow(table, foil.Name.Value, GermanFormat.Number(foil.Amount.Value), needed);
            if(forCounting)
            {
                MakeRoomForWriting(row);
            }
        }
    }

    private static void MakeRoomForWriting(Row row)
    {
        row.HeightRule = RowHeightRule.AtLeast;
        row.Height = Unit.FromCentimeter(0.9);
        row.VerticalAlignment = VerticalAlignment.Center;
    }
}
