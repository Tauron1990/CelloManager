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
}
