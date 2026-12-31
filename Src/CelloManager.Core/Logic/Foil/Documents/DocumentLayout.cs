using System.Text;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>The common appearance of all documents.</summary>
internal static class DocumentLayout
{
    // Even the widest letters of a word of this length fit into the narrowest column with names.
    private const int MaxUnbrokenLength = 20;

    private const string BreakOpportunity = "\u200B";

    public static Document CreateDocument(string title)
    {
        Document document = new();
        document.Info.Title = title;
        Style normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = EmbeddedFontResolver.FamilyName;
        normal.Font.Size = 10;
        ConfigureHeading(document.Styles[StyleNames.Heading1]!, 16, 0, 2);
        ConfigureHeading(document.Styles[StyleNames.Heading2]!, 12, 12, 4);
        return document;
    }

    /// <summary>Starts a new page with footer and heading.</summary>
    public static Section AddPage(Document document, string title, string? subtitle = null)
    {
        Section section = document.AddSection();
        SetUpPage(document, section);
        AddFooter(section);
        section.AddParagraph(title, StyleNames.Heading1);
        if(subtitle is not null)
        {
            section.AddParagraph(subtitle);
        }

        return section;
    }

    /// <summary>Adds a headed table whose first row is repeated on every page.</summary>
    public static Table AddTable(Section section, string heading, params (string Title, double Width)[] columns)
    {
        section.AddParagraph(MakeBreakable(heading), StyleNames.Heading2);
        Table table = section.AddTable();
        table.Borders.Width = 0.5;
        table.TopPadding = table.BottomPadding = Unit.FromMillimeter(1);
        foreach ((_, double width) in columns)
        {
            Column column = table.AddColumn(Unit.FromCentimeter(width));
            column.Format.Alignment = table.Columns.Count == 1 ? ParagraphAlignment.Left : ParagraphAlignment.Right;
        }

        Row titles = AddRow(table, [.. columns.Select(column => column.Title)]);
        titles.HeadingFormat = true;
        titles.Format.Font.Bold = true;
        titles.Shading.Color = Colors.LightGray;
        return table;
    }

    /// <summary>Adds a row; cells without a text stay empty.</summary>
    public static Row AddRow(Table table, params string[] texts)
    {
        Row row = table.AddRow();
        for (int index = 0; index < texts.Length; index++)
        {
            row.Cells[index].AddParagraph(MakeBreakable(texts[index]));
        }

        return row;
    }

    public static void AddTotal(Section section, string total)
    {
        Paragraph paragraph = section.AddParagraph(total);
        paragraph.Format.Font.Bold = true;
        paragraph.Format.SpaceBefore = 12;
    }

    private static void ConfigureHeading(Style style, int size, int spaceBefore, int spaceAfter)
    {
        style.Font.Bold = true;
        style.Font.Size = size;
        style.ParagraphFormat.SpaceBefore = spaceBefore;
        style.ParagraphFormat.SpaceAfter = spaceAfter;
        style.ParagraphFormat.KeepWithNext = true;
    }

    private static void SetUpPage(Document document, Section section)
    {
        section.PageSetup = document.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        section.PageSetup.TopMargin = section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(1);
    }

    private static void AddFooter(Section section)
    {
        Paragraph footer = section.Footers.Primary.AddParagraph();
        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.AddText("Seite ");
        footer.AddPageField();
        footer.AddText(" von ");
        footer.AddNumPagesField();
    }

    // The library breaks lines only at blanks and would let a longer word run into the next column.
    private static string MakeBreakable(string text)
        => string.Join(' ', text.Split(' ').Select(word => word.Length > MaxUnbrokenLength ? string.Join(BreakOpportunity, word.EnumerateRunes()) : word));
}
