// ReSharper disable All

using System.Globalization;
using CelloManager.Core.Logic.Foil.Documents;
using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;
using Xunit;

namespace CelloManager.Core.Tests.Documents;

public sealed class OrderDocumentTests
{
    private static readonly DateTimeOffset Time = new(2026, 12, 29, 22, 59, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(2), "Test", "Test");

    [Fact]
    public void OrderShowsItsFoilsPerCategoryInTheOrderOfTheFoilView()
    {
        PendingOrder order = new(EntityId.CreateNew(), [List("Matt", ("50", 3), ("100", 1), ("70", 4)), List("Glanz", ("60", 1200))], Time);

        Assert.Equal(
            [
                "Bestellung vom 30.12.2026 00:59",
                "Glanz",
                "# Name | Menge",
                "60 | 1.200",
                "Matt",
                "# Name | Menge",
                "100 | 1",
                "70 | 4",
                "50 | 3",
                "Gesamt: 1.208 Rollen",
            ],
            DocumentText.Lines(OrderDocument.Create([order], Zone)));
    }

    [Fact]
    public void OneRollUsesTheSingular()
        => Assert.Equal("Gesamt: 1 Rolle", DocumentText.Lines(OrderDocument.Create([Order(Time, ("50", 1))], Zone))[^1]);

    [Fact]
    public async Task EveryOrderStartsOnANewPageWithTheNewestFirst()
    {
        PendingOrder[] orders = [Order(Time.AddDays(-1), ("50", 1)), Order(Time, ("60", 2)), Order(Time.AddDays(-2), ("70", 3))];

        Document document = OrderDocument.Create(orders, Zone);

        Section[] sections = DocumentText.Sections(document);
        Assert.Equal(
            ["Bestellung vom 30.12.2026 00:59", "Bestellung vom 29.12.2026 00:59", "Bestellung vom 28.12.2026 00:59"],
            sections.Select(section => DocumentText.Lines(section)[0]));
        Assert.Equal(["Gesamt: 2 Rollen", "Gesamt: 1 Rolle", "Gesamt: 3 Rollen"], sections.Select(section => DocumentText.Lines(section)[^1]));
        Assert.Equal(3, PdfContent.CountPages(await PdfRenderer.Render(document)));
    }

    [Fact]
    public void PagesAreCountedOverTheWholeFile()
    {
        Section[] sections = DocumentText.Sections(OrderDocument.Create([Order(Time, ("50", 1)), Order(Time.AddDays(1), ("60", 2))], Zone));

        Assert.Equal(2, sections.Length);

        // The field for the pages of the file, not the one for the pages of a section. A starting number would begin again.
        Assert.All(sections, section => Assert.Equal("Seite {page} von {pages}", DocumentText.Footer(section)));
        Assert.All(sections, section => Assert.Equal(0, section.PageSetup.StartingNumber));
    }

    [Fact]
    public async Task LongNamesWithoutBlanksAreWrappedAndStayComplete()
    {
        string longName = new('W', 97);
        (string, int)[] shortNames = [.. Enumerable.Range(100, 60).Select(number => ($"{number}", 5))];
        (string, int)[] longNames = [.. Enumerable.Range(100, 60).Select(number => ($"{number}{longName}", 5))];
        Document document = OrderDocument.Create([Order(Time, longNames)], Zone);

        Assert.Equal(60, DocumentText.Lines(document).Count(line => line.EndsWith($"{longName} | 5", StringComparison.Ordinal)));
        int expected = PdfContent.CountPages(await PdfRenderer.Render(OrderDocument.Create([Order(Time, shortNames)], Zone)));
        Assert.True(PdfContent.CountPages(await PdfRenderer.Render(document)) > expected);
    }

    [Fact]
    public void LanguageOfTheCallerChangesNothing()
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            string[] lines = DocumentText.Lines(OrderDocument.Create([Order(Time, ("2,5", 1), ("10", 1200))], Zone));

            Assert.Equal(["Bestellung vom 30.12.2026 00:59", "Matt", "# Name | Menge", "10 | 1.200", "2,5 | 1", "Gesamt: 1.201 Rollen"], lines);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }

    private static PendingOrder Order(DateTimeOffset time, params (string Name, int Amount)[] foils) => new(EntityId.CreateNew(), [List("Matt", foils)], time);

    private static OrderedSpoolList List(string category, params (string Name, int Amount)[] foils)
        => new(category, [.. foils.Select(foil => new OrderedSpool(SpoolData.CreateId(foil.Name, category), category, foil.Name, foil.Amount))]);
}
