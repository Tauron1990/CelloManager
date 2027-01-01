using CelloManager.Core.Data;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Stores the mail templates and renders them. Names, addresses and texts are never logged.</summary>
#pragma warning disable CS9113 // Not implemented yet
public sealed class MailTemplateManager(OptionsRepository options, ILogger<MailTemplateManager> logger) : IMailTemplateManager
#pragma warning restore CS9113
{
    public IObservable<MailTemplateList> Templates => throw new NotImplementedException();

    public Task<ErrorMessage?> Save(MailTemplate template) => throw new NotImplementedException();

    public Task<bool> Delete(EntityId id) => throw new NotImplementedException();

    public Task<MailPreviewResult> Preview(MailTemplate template) => throw new NotImplementedException();

    public Task<OrderMailResult> CreateMail(EntityId templateId, MailInput input) => throw new NotImplementedException();
}
