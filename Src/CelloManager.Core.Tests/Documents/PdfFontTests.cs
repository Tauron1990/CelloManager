// ReSharper disable All

using CelloManager.Core.Logic.Foil.Documents;
using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;
using Xunit;

namespace CelloManager.Core.Tests.Documents;

/// <summary>The documents must not depend on the fonts of the computer; a server with Linux usually has no Arial.</summary>
public sealed class PdfFontTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 31, 9, 5, 0, TimeSpan.FromHours(1));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FoilListsContainOnlyTheSuppliedFont(bool forCounting)
        => Assert.Equal(
            ["Liberation Sans", "Liberation Sans,Bold"],
            PdfContent.EmbeddedFonts(await PdfRenderer.Render(FoilListDocument.Create([SpoolData.New("50", "Matt", 2, 3)], Created, forCounting))));

    [Fact]
    public async Task OrdersContainOnlyTheSuppliedFont()
    {
        PendingOrder order = new(EntityId.CreateNew(), [new OrderedSpoolList("Matt", [new OrderedSpool(SpoolData.CreateId("50", "Matt"), "Matt", "50", 3)])], Created);

        Assert.Equal(
            ["Liberation Sans", "Liberation Sans,Bold"],
            PdfContent.EmbeddedFonts(await PdfRenderer.Render(OrderDocument.Create([order], TimeZoneInfo.Utc))));
    }

    [Theory]
    [InlineData("Arial", false, false, "Liberation Sans")]
    [InlineData("Courier New", false, false, "Liberation Sans")]
    [InlineData("Unbekannte Schrift", false, false, "Liberation Sans")]
    [InlineData("Unbekannte Schrift", true, false, "Liberation Sans,Bold")]
    [InlineData("Unbekannte Schrift", false, true, "Liberation Sans")]
    [InlineData("Unbekannte Schrift", true, true, "Liberation Sans,Bold")]
    public async Task EveryFontIsReplacedByTheSuppliedOne(string name, bool bold, bool italic, string expected)
    {
        Document document = new();
        Paragraph paragraph = document.AddSection().AddParagraph("Prüfung – Übergröße");
        paragraph.Format.Font.Name = name;
        paragraph.Format.Font.Bold = bold;
        paragraph.Format.Font.Italic = italic;

        Assert.Equal([expected], PdfContent.EmbeddedFonts(await PdfRenderer.Render(document)));
    }
}
