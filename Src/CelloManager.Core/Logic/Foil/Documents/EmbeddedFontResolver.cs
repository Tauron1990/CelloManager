using PdfSharp.Fonts;

namespace CelloManager.Core.Logic.Foil.Documents;

/// <summary>Supplies the embedded font Liberation Sans, so that the documents do not depend on the fonts of the server.</summary>
internal sealed class EmbeddedFontResolver : IFontResolver
{
    public const string FamilyName = "Liberation Sans";

    private const string Regular = "LiberationSans-Regular.ttf";
    private const string Bold = "LiberationSans-Bold.ttf";

    // The family is ignored, because MigraDoc also requires Courier New, even if no document uses it.
    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(isBold ? Bold : Regular, false, isItalic);

    public byte[] GetFont(string faceName)
    {
        using Stream resource = typeof(EmbeddedFontResolver).Assembly.GetManifestResourceStream(faceName)
                             ?? throw new InvalidOperationException($"The embedded font '{faceName}' is missing.");
        byte[] content = new byte[resource.Length];
        resource.ReadExactly(content);
        return content;
    }
}
