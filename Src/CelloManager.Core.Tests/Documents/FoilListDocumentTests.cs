// ReSharper disable All

using System.Globalization;
using CelloManager.Core.Logic.Foil.Documents;
using ColloManager.Services.Data;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using Xunit;

namespace CelloManager.Core.Tests.Documents;

public sealed class FoilListDocumentTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 31, 9, 5, 0, TimeSpan.FromHours(1));

    private static readonly SpoolData[] Foils =
    [
        SpoolData.New("50", "Matt", 2, SpoolAmount.NotSet),
        SpoolData.New("60", "Glanz", 1, 0),
        SpoolData.New("100", "Matt", 0, 12),
        SpoolData.New("70", "Matt", 4, 6),
    ];

    [Fact]
    public void StockListShowsAllFoilsPerCategoryInTheOrderOfTheFoilView()
        => Assert.Equal(
            [
                "Folienbestand",
                "Stand: 31.12.2026 09:05",
                "Glanz",
                "# Name | Anzahl | Benötigt",
                "60 | 1 | 0",
                "Matt",
                "# Name | Anzahl | Benötigt",
                "100 | 0 | 12",
                "70 | 4 | 6",
                "50 | 2 | –",
                "Gesamt: 7 Rollen",
            ],
            DocumentText.Lines(FoilListDocument.Create(Foils, Created, false)));

    [Fact]
    public void CountListHasAnAdditionalEmptyColumn()
        => Assert.Equal(
            [
                "Inventurliste",
                "Stand: 31.12.2026 09:05",
                "Glanz",
                "# Name | Anzahl | Benötigt | Gezählt",
                "60 | 1 | 0 | ",
                "Matt",
                "# Name | Anzahl | Benötigt | Gezählt",
                "100 | 0 | 12 | ",
                "70 | 4 | 6 | ",
                "50 | 2 | – | ",
                "Gesamt: 7 Rollen",
            ],
            DocumentText.Lines(FoilListDocument.Create(Foils, Created, true)));

    [Fact]
    public void CountedAmountsHaveSpaceForWriting()
    {
        Assert.All(
            DocumentText.Tables(FoilListDocument.Create(Foils, Created, true)),
            table =>
            {
                Assert.True(table.Columns[3].Width.Centimeter >= 3);
                Assert.All(table.Rows.Cast<Row>().Where(row => !row.HeadingFormat), row => Assert.True(row.Height.Centimeter >= 0.8));
            });
    }

    [Theory]
    [InlineData(0, "Gesamt: 0 Rollen")]
    [InlineData(1, "Gesamt: 1 Rolle")]
    [InlineData(2, "Gesamt: 2 Rollen")]
    [InlineData(1234, "Gesamt: 1.234 Rollen")]
    public void TotalCountsTheRolls(int amount, string expected)
        => Assert.Equal(expected, DocumentText.Lines(FoilListDocument.Create([SpoolData.New("50", "Matt", amount, 5000)], Created, false))[^1]);

    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("ar-SA")]
    public void LanguageOfTheCallerChangesNothing(string caller)
    {
        // English reads 2,5 as 25, and Swedish sorts Ä after Z.
        SpoolData[] foils = [SpoolData.New("2,5", "Zebra", 1234, 5678), SpoolData.New("10", "Zebra", 1, 2), SpoolData.New("50", "Ärmel", 3, 4)];
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo uiCulture = CultureInfo.CurrentUICulture;
        CultureInfo expected = CultureInfo.GetCultureInfo(caller);
        try
        {
            CultureInfo.CurrentCulture = expected;
            CultureInfo.CurrentUICulture = expected;

            string[] lines = DocumentText.Lines(FoilListDocument.Create(foils, Created, false));

            Assert.Equal(
                [
                    "Folienbestand",
                    "Stand: 31.12.2026 09:05",
                    "Ärmel",
                    "# Name | Anzahl | Benötigt",
                    "50 | 3 | 4",
                    "Zebra",
                    "# Name | Anzahl | Benötigt",
                    "10 | 1 | 2",
                    "2,5 | 1.234 | 5.678",
                    "Gesamt: 1.238 Rollen",
                ],
                lines);
            Assert.Equal(expected, CultureInfo.CurrentCulture);
            Assert.Equal(expected, CultureInfo.CurrentUICulture);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }

    [Fact]
    public void FooterNamesThePageAndTheNumberOfPages()
        => Assert.Equal("Seite {page} von {pages}", DocumentText.Footer(Assert.Single(DocumentText.Sections(FoilListDocument.Create(Foils, Created, false)))));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LongListContinuesOnFurtherPages(bool forCounting)
    {
        SpoolData[] foils = [.. Enumerable.Range(1, 200).Select(number => SpoolData.New($"{number}", "Matt", 1, 2))];

        Assert.Equal(1, PdfContent.CountPages(await PdfRenderer.Render(FoilListDocument.Create(Foils, Created, forCounting))));
        Assert.InRange(PdfContent.CountPages(await PdfRenderer.Render(FoilListDocument.Create(foils, Created, forCounting))), 3, 20);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LongNamesWithoutBlanksAreWrappedAndStayComplete(bool forCounting)
    {
        string longName = new('W', 97);
        SpoolData[] shortNames = [.. Enumerable.Range(100, 60).Select(number => SpoolData.New($"{number}", "Matt", 1, 2))];
        SpoolData[] longNames = [.. Enumerable.Range(100, 60).Select(number => SpoolData.New($"{number}{longName}", "Matt", 1, 2))];
        Document document = FoilListDocument.Create(longNames, Created, forCounting);

        Assert.Equal(60, DocumentText.Lines(document).Count(line => line.Contains($"{longName} | 1 | 2", StringComparison.Ordinal)));
        int expected = PdfContent.CountPages(await PdfRenderer.Render(FoilListDocument.Create(shortNames, Created, forCounting)));
        Assert.True(PdfContent.CountPages(await PdfRenderer.Render(document)) > expected);
    }

    [Fact]
    public async Task LongCategoriesAreWrappedAndStayComplete()
    {
        string longName = new('W', 95);
        SpoolData[] shortNames = [.. Enumerable.Range(100, 60).Select(number => SpoolData.New("50", $"K{number}", 1, 2))];
        SpoolData[] longNames = [.. Enumerable.Range(100, 60).Select(number => SpoolData.New("50", $"K{number}{longName}", 1, 2))];
        Document document = FoilListDocument.Create(longNames, Created, false);

        Assert.Equal(60, DocumentText.Lines(document).Count(line => line.EndsWith(longName, StringComparison.Ordinal)));
        int expected = PdfContent.CountPages(await PdfRenderer.Render(FoilListDocument.Create(shortNames, Created, false)));
        Assert.True(PdfContent.CountPages(await PdfRenderer.Render(document)) > expected);
    }
}
