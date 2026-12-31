using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Foil.Documents;

/// <summary>The PDF or the reason why there is none. It cannot be serialized; the API transfers the error with its own status code.</summary>
public union PdfFileResult(PdfFile, ErrorMessage);
