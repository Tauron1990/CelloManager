// ReSharper disable All

using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace CelloManager.Core.Tests.Documents;

/// <summary>Checks the bytes of a finished PDF.</summary>
internal static class PdfContent
{
    /// <summary>Checks that the PDF is complete and has only pages in A4 portrait, and returns the number of its pages.</summary>
    public static int CountPages(byte[] content)
    {
        using MemoryStream stream = new(content);
        using PdfDocument document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        foreach (PdfPage page in document.Pages)
        {
            Assert.Equal(210, page.Width.Millimeter, 0.5);
            Assert.Equal(297, page.Height.Millimeter, 0.5);
        }

        return document.PageCount;
    }

    /// <summary>Returns the names of all fonts used by the pages, and checks that the PDF contains their font files.</summary>
    public static string[] EmbeddedFonts(byte[] content)
    {
        using MemoryStream stream = new(content);
        using PdfDocument document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        SortedSet<string> names = new(StringComparer.Ordinal);
        foreach (PdfPage page in document.Pages)
        {
            PdfDictionary fonts = page.Elements.GetDictionary("/Resources")!.Elements.GetDictionary("/Font")!;
            foreach (string key in fonts.Elements.Keys)
            {
                PdfDictionary font = fonts.Elements.GetDictionary(key)!;
                if(font.Elements.GetArray("/DescendantFonts") is { } descendants) font = descendants.Elements.GetDictionary(0)!;
                Assert.NotNull(font.Elements.GetDictionary("/FontDescriptor")!.Elements.GetDictionary("/FontFile2"));

                // An embedded part of a font has a prefix of six letters, for example ABCDEF+Name.
                names.Add(font.Elements.GetName("/BaseFont").TrimStart('/').Split('+')[^1]);
            }
        }

        return [.. names];
    }
}
