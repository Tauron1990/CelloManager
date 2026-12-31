using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using obo.MailtoBuilder;
using Scriban;
using Scriban.Parsing;
using Scriban.Runtime;
using Scriban.Syntax;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Turns an order into a mail with the template of the settings.</summary>
public static class OrderMailRenderer
{
    /// <summary>Longer links are cut or ignored by some browsers and mail programs.</summary>
    public const int MaxLinkLength = 2000;

    private const int MaxIterations = 10_000;
    private const int MaxTextLength = 100_000;

    private static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(2);

    /// <summary>Returns the mail, or an error with a reason for the user.</summary>
    public static OrderMailResult Render(OrderMailSettings settings, PendingOrder order)
    {
        Template template = Template.Parse(settings.Template);
        if(template.HasErrors)
        {
            return CreateError(string.Join(Environment.NewLine, template.Messages.Where(message => message.Type == ParserMessageType.Error).Select(message => Describe(message.Span, message.Message))));
        }

        try
        {
            using CancellationTokenSource timeout = new(MaxDuration);
            return CreateMail(settings, template.Render(CreateContext(settings, order, timeout.Token)).ReplaceLineEndings("\n"));
        }
        catch (ScriptAbortException)
        {
            return CreateError("Das Erzeugen des Textes dauert zu lange.");
        }
        catch (ScriptRuntimeException error)
        {
            return CreateError(Describe(error.Span, error.OriginalMessage));
        }
        catch (ArgumentException error)
        {
            // The builder rejects control characters, which a template can produce.
            return CreateError($"Der Link kann nicht erstellt werden: {error.Message}");
        }
    }

    // Only explicitly added values are reachable from the template; it has no access to .NET objects or files.
    private static TemplateContext CreateContext(OrderMailSettings settings, PendingOrder order, CancellationToken cancellationToken)
    {
        ScriptArray categories =
        [
            .. order.Spools.OrderBy(list => list.Category, ReadySpoolSorter.CategorySorter).Select(CreateCategory),
        ];
        ScriptObject variables = new(StringComparer.Ordinal)
                                 {
                                     ["anrede"] = settings.Salutation,
                                     ["datum"] = order.Time.ToLocalTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                                     ["gesamt"] = order.Spools.SelectMany(list => list.Spools).Sum(spool => spool.Amount.Value),
                                     ["kategorien"] = categories,
                                 };
        TemplateContext context = new(StringComparer.Ordinal)
                                  {
                                      StrictVariables = true,
                                      EnableRelaxedMemberAccess = false,
                                      LoopLimit = MaxIterations,
                                      OutputLimit = MaxTextLength,
                                      OnOutputLimit = ScriptLimitBehavior.Throw,
                                      CancellationToken = cancellationToken,
                                  };
        context.PushGlobal(variables);
        return context;
    }

    private static ScriptObject CreateCategory(OrderedSpoolList list)
    {
        ScriptArray foils =
        [
            .. list.Spools
                   .OrderBy(spool => spool.Name, ReadySpoolSorter.NameSorter)
                   .Select(spool => new ScriptObject(StringComparer.Ordinal) { ["name"] = spool.Name.Value, ["menge"] = spool.Amount.Value }),
        ];
        return new ScriptObject(StringComparer.Ordinal) { ["name"] = list.Category.Value, ["folien"] = foils };
    }

    private static OrderMail CreateMail(OrderMailSettings settings, string body)
    {
        MailtoBuilder builder = MailtoBuilder.Create().SetSubject(settings.Subject);
        if(settings.Recipient.Length > 0)
        {
            builder.AddRecipient(settings.Recipient);
        }

        string link = builder.SetBody(body).Build();
        return link.Length <= MaxLinkLength
            ? new OrderMail(settings.Recipient, settings.Subject, body, link, true)
            : new OrderMail(settings.Recipient, settings.Subject, body, builder.ClearBody().Build(), false);
    }

    private static string Describe(SourceSpan span, string message)
        => $"Zeile {span.Start.Line + 1}, Spalte {span.Start.Column + 1}: {message}";

    private static ErrorMessage CreateError(string message) => new("Bestell-E-Mail", message);
}
