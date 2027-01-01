// ReSharper disable All

using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the mail templates in memory and records every request.</summary>
internal sealed class FakeMailTemplateManager : IMailTemplateManager, IDisposable
{
    public BehaviorSubject<MailTemplateList> Current { get; } = new(new MailTemplateList([], true));

    /// <summary>False until the server has answered; must be set before the page is opened.</summary>
    public bool IsConnected { get; set; } = true;

    /// <summary>The rejection of the server for every request with a template or input.</summary>
    public ErrorMessage? Rejection { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    public OrderMail Mail { get; set; } = new("a@example.com", "Betreff", "Text", "mailto:a@example.com?subject=Betreff&body=Text", true);

    public MailPreview PreviewedMail { get; set; } = new("Betreff der Vorschau", "Text der Vorschau\nZeile 2");

    public List<MailTemplate> Saved { get; } = [];

    public List<MailTemplate> Previewed { get; } = [];

    public List<EntityId> Deleted { get; } = [];

    public List<(EntityId TemplateId, MailInput Input)> Created { get; } = [];

    public IObservable<MailTemplateList> Templates => IsConnected ? Current : Observable.Never<MailTemplateList>();

    public void Dispose() => Current.Dispose();

    public void Show(params MailTemplate[] templates) => Current.OnNext(new MailTemplateList([.. templates], true));

    public Task<ErrorMessage?> Save(MailTemplate template)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        if(Rejection is null)
        {
            Saved.Add(template);
            Show([.. Current.Value.Templates.Where(other => other.Id != template.Id), template]);
        }

        return Task.FromResult(Rejection);
    }

    public Task<bool> Delete(EntityId id)
    {
        if(RequestError is not null)
        {
            return Task.FromException<bool>(RequestError);
        }

        Deleted.Add(id);
        bool exists = Current.Value.Templates.Any(template => template.Id == id);
        Show([.. Current.Value.Templates.Where(template => template.Id != id)]);
        return Task.FromResult(exists);
    }

    public Task<MailPreviewResult> Preview(MailTemplate template)
    {
        if(RequestError is not null)
        {
            return Task.FromException<MailPreviewResult>(RequestError);
        }

        Previewed.Add(template);
        return Task.FromResult<MailPreviewResult>(Rejection is null ? PreviewedMail : Rejection);
    }

    public Task<OrderMailResult> CreateMail(EntityId templateId, MailInput input)
    {
        if(RequestError is not null)
        {
            return Task.FromException<OrderMailResult>(RequestError);
        }

        Created.Add((templateId, input));
        return Task.FromResult<OrderMailResult>(Rejection is null ? Mail : Rejection);
    }
}
