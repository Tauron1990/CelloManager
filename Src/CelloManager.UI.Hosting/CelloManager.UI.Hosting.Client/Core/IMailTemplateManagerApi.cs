using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Mails;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IMailTemplateManagerApi
{
    [Put("/save")]
    Task Save([Body] MailTemplate template);

    [Delete("/delete/{id}")]
    Task Delete(EntityId id);

    [Post("/preview")]
    Task<MailPreview> Preview([Body] MailTemplate template);

    [Post("/create")]
    Task<OrderMail> CreateMail([Body] CreateMailRequest request);
}
