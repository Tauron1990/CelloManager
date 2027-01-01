using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace ColloManager.Services.Logic.Mails;

public interface IMailTemplateManager
{
    /// <summary>The current templates.</summary>
    IObservable<MailTemplateList> Templates { get; }

    /// <summary>Checks the template and adds it or replaces the one with the same id. Returns the reason if it is rejected; nothing changes then.</summary>
    Task<ErrorMessage?> Save(MailTemplate template);

    /// <summary>Returns false if the template does not exist (any more).</summary>
    Task<bool> Delete(EntityId id);

    /// <summary>Checks the template like <see cref="Save" /> and renders it with sample values without storing anything.</summary>
    Task<MailPreviewResult> Preview(MailTemplate template);

    /// <summary>Renders a mail with the stored template without storing anything.</summary>
    Task<OrderMailResult> CreateMail(EntityId templateId, MailInput input);
}
