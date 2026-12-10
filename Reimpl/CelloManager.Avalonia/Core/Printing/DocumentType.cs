namespace CelloManager.Core.Printing;

public union DocumentType(NoneType, ImageType, TextType, PdfType, PrintType, MailType)
{
    public static NoneType None => new();
    public static ImageType Image => new();
    public static TextType Text => new();
    public static PdfType Pdf => new();
    public static PrintType Print => new();
    public static MailType Mail => new();
}

#pragma warning disable MA0048
public sealed record NoneType;
public sealed record ImageType;
public sealed record TextType;
public sealed record PdfType;
public sealed record PrintType;
public sealed record MailType;