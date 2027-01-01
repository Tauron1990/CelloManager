using System.Net;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class MailTemplateManagerApi(IEventApi events, IMailTemplateManagerApi api) : IMailTemplateManager
{
    public IObservable<MailTemplateList> Templates => events.MailTemplates;

    public async Task<ErrorMessage?> Save(MailTemplate template)
    {
        try
        {
            await api.Save(template).ConfigureAwait(false);
            return null;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    public async Task<bool> Delete(EntityId id)
    {
        try
        {
            await api.Delete(id).ConfigureAwait(false);
            return true;
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<MailPreviewResult> Preview(MailTemplate template)
    {
        try
        {
            return await api.Preview(template).ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    public async Task<OrderMailResult> CreateMail(EntityId templateId, MailInput input)
    {
        try
        {
            return await api.CreateMail(new CreateMailRequest(templateId, input)).ConfigureAwait(false);
        }
        catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            return await ReadError(e).ConfigureAwait(false);
        }
    }

    private static async Task<ErrorMessage> ReadError(ApiException error)
        => await error.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("E-Mail-Vorlagen", error.Message);
}
