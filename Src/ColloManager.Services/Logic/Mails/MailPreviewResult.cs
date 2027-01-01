using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Mails;

/// <summary>The preview or the reason why there is none. It cannot be serialized; the API transfers the error with its own status code.</summary>
public union MailPreviewResult(MailPreview, ErrorMessage);
