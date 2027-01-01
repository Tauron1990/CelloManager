using ColloManager.Services.Data;

namespace ColloManager.Services.Logic.Mails;

public sealed record CreateMailRequest(EntityId TemplateId, MailInput Input);
