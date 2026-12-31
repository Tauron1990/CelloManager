using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp;
using PdfSharp.Fonts;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Turns a document into the bytes of a PDF.</summary>
public static class PdfRenderer
{
    // The library promises no thread safety, so only one document is rendered at a time in the whole process.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    // The library requires both settings before its first use, and both apply to the whole process.
    static PdfRenderer()
    {
        PdfSharpLicense.SetAgplLicense();
        GlobalFontSettings.FontResolver = new EmbeddedFontResolver();
    }

    public static async Task<byte[]> Render(Document document)
    {
        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            // Rendering on the thread pool keeps the dispatcher of a server-side user interface free.
            return await Task.Run(() => RenderCore(document)).ConfigureAwait(false);
        }
        finally
        {
            Gate.Release();
        }
    }

    private static byte[] RenderCore(Document document)
    {
        PdfDocumentRenderer renderer = new() { Document = document };
        renderer.RenderDocument();
        using MemoryStream stream = new();
        renderer.Save(stream, false);
        return stream.ToArray();
    }
}
