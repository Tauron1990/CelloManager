// ReSharper disable All

using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Fields;
using MigraDoc.DocumentObjectModel.Tables;

namespace CelloManager.Core.Tests.Documents;

/// <summary>Reads the text of a document model. In the finished PDF the text consists of glyph numbers.</summary>
internal static class DocumentText
{
    /// <summary>
    ///     One line per paragraph and per table row. The cells of a row are separated by <c> | </c>, and a row that is repeated
    ///     on every page starts with <c># </c>.
    /// </summary>
    public static string[] Lines(Section section) => [.. section.Elements.Cast<DocumentObject>().SelectMany(Lines)];

    public static string[] Lines(Document document) => [.. Sections(document).SelectMany(Lines)];

    public static Section[] Sections(Document document) => [.. document.Sections.Cast<Section>()];

    public static Table[] Tables(Document document) => [.. Sections(document).SelectMany(section => section.Elements.OfType<Table>())];

    public static string Footer(Section section) => string.Concat(section.Footers.Primary.Elements.OfType<Paragraph>().Select(Text));

    private static IEnumerable<string> Lines(DocumentObject element)
        => element switch
        {
            Paragraph paragraph => [Text(paragraph)],
            Table table => table.Rows.Cast<Row>().Select(Line),
            _ => throw new NotSupportedException($"Unexpected element: {element.GetType().Name}"),
        };

    private static string Line(Row row)
        => (row.HeadingFormat ? "# " : string.Empty)
         + string.Join(" | ", Enumerable.Range(0, row.Table!.Columns.Count).Select(column => string.Concat(row.Cells[column].Elements.OfType<Paragraph>().Select(Text))));

    private static string Text(Paragraph paragraph) => Text(paragraph.Elements);

    private static string Text(ParagraphElements elements) => string.Concat(elements.Cast<DocumentObject>().Select(Text));

    private static string Text(DocumentObject element)
        => element switch
        {
            // Invisible characters may allow line breaks within a word.
            Text text => text.Content.Replace("\u200B", string.Empty, StringComparison.Ordinal),
            FormattedText formatted => Text(formatted.Elements),
            PageField => "{page}",
            NumPagesField => "{pages}",
            _ => throw new NotSupportedException($"Unexpected element: {element.GetType().Name}"),
        };
}
