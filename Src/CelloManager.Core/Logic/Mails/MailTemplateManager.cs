using System.Collections.Immutable;
using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Mails;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Stores the mail templates and renders them. Names, addresses and texts are never logged.</summary>
public sealed class MailTemplateManager(OptionsRepository options, ILogger<MailTemplateManager> logger) : IMailTemplateManager
{
    /// <summary>The key of the stored templates; changing it loses them.</summary>
    public const string OptionKey = "MailTemplates";

    private const string ErrorName = "E-Mail-Vorlagen";

    private const string UnreadableMessage = "Die gespeicherten Vorlagen sind nicht lesbar. Damit sie nicht überschrieben werden, wird nichts gespeichert.";

    // All templates share one entry, so a change must not start from a state that another one is about to replace.
    private readonly SemaphoreSlim _mutationGate = new(1, 1);

    public IObservable<MailTemplateList> Templates => options.Watch(OptionKey).Select(Read).DistinctUntilChanged();

    public async Task<ErrorMessage?> Save(MailTemplate template)
    {
        // Rendering may take seconds and does not depend on the other templates.
        if(FindTemplateProblem(template) is { } problem)
        {
            return Reject(problem);
        }

        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            MailTemplateList current = await Templates.FirstAsync();
            if(FindListProblem(current, template) is { } conflict)
            {
                return Reject(conflict);
            }

            await Store(current.Templates.RemoveAll(other => other.Id == template.Id).Add(template)).ConfigureAwait(false);
        }
        finally
        {
            _mutationGate.Release();
        }

        logger.LogInformation(new EventId(10_000, "MailTemplateSaved"), "The mail template {TemplateId} was saved", template.Id);
        return null;
    }

    public async Task<bool> Delete(EntityId id)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            MailTemplateList current = await Templates.FirstAsync();
            if(current.Templates.All(template => template.Id != id))
            {
                return false;
            }

            await Store(current.Templates.RemoveAll(template => template.Id == id)).ConfigureAwait(false);
        }
        finally
        {
            _mutationGate.Release();
        }

        logger.LogInformation(new EventId(10_001, "MailTemplateDeleted"), "The mail template {TemplateId} was deleted", id);
        return true;
    }

    public async Task<MailPreviewResult> Preview(MailTemplate template)
    {
        string? problem = FindTemplateProblem(template) ?? FindListProblem(await Templates.FirstAsync(), template);
        return problem is null ? MailTemplateRenderer.Preview(template, Today()) : Reject(problem);
    }

    public async Task<OrderMailResult> CreateMail(EntityId templateId, MailInput input)
    {
        MailTemplateList current = await Templates.FirstAsync();
        if(!current.IsReadable)
        {
            return new ErrorMessage(ErrorName, UnreadableMessage);
        }

        if(current.Templates.Find(template => template.Id == templateId) is not { } found)
        {
            return new ErrorMessage(ErrorName, "Die Vorlage gibt es nicht mehr. Sie wurde vermutlich inzwischen gelöscht.");
        }

        OrderMailResult result = MailTemplateRenderer.Render(found, input, Today());
        if(result is ErrorMessage)
        {
            logger.LogWarning(new EventId(10_004, "MailFromTemplateFailed"), "No mail could be created with the template {TemplateId}", templateId);
        }

        return result;
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);

    // Rules, then the recipient, then the texts, so that saving and the preview report the same.
    private static string? FindTemplateProblem(MailTemplate template)
    {
        if(template.FindProblem() is { } problem)
        {
            return problem;
        }

        if(!MailLink.IsValidRecipient(template.Recipient))
        {
            return "Empfänger: Diese Adresse wird nicht unterstützt.";
        }

        return MailTemplateRenderer.Preview(template, Today()) is ErrorMessage error ? error.Message : null;
    }

    private static string? FindListProblem(MailTemplateList current, MailTemplate template)
    {
        if(!current.IsReadable)
        {
            return UnreadableMessage;
        }

        string name = template.Name.Trim();
        if(current.Templates.Exists(other => other.Id != template.Id && string.Equals(other.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
        {
            return "Name: Eine andere Vorlage heißt schon so.";
        }

        return current.Templates.Count >= MailTemplateList.MaxTemplates && current.Templates.All(other => other.Id != template.Id)
            ? $"Es sind höchstens {MailTemplateList.MaxTemplates} Vorlagen möglich."
            : null;
    }

    private ErrorMessage Reject(string problem)
    {
        logger.LogDebug(new EventId(10_002, "MailTemplateRejected"), "A mail template was rejected because it is invalid");
        return new ErrorMessage(ErrorName, problem);
    }

    private Task Store(ImmutableList<MailTemplate> templates)
        => options.AddOrUpdate(OptionKey, new StoredMailTemplates(templates), SerializerContext.Instance.StoredMailTemplates);

    // An error must not leave the stream, because it would end the event connection of the browser.
    private MailTemplateList Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return new MailTemplateList([], true);
        }

        try
        {
            if(entry.Value.Deserialize(SerializerContext.Instance.StoredMailTemplates) is { Templates: { } templates }
            && templates.TrueForAll(template => template is not null && template.IsComplete()))
            {
                return new MailTemplateList(templates, true);
            }

            logger.LogWarning(new EventId(10_003, "MailTemplatesUnreadable"), "The stored mail templates are incomplete; they are not used and not overwritten");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(10_003, "MailTemplatesUnreadable"), error, "The stored mail templates are unreadable; they are not used and not overwritten");
        }

        return new MailTemplateList([], false);
    }
}
