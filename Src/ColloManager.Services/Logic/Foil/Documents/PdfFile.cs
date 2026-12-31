namespace ColloManager.Services.Logic.Foil.Documents;

/// <summary>A complete PDF that the browser saves as a file.</summary>
/// <param name="Name">The file name with its extension.</param>
/// <param name="Content">The bytes of the PDF.</param>
public sealed record PdfFile(string Name, byte[] Content);
