using System.Globalization;
using CelloManager.Core.Logic.Mails;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Scriban.Runtime;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Turns an order into a mail with the template of the settings.</summary>
public static class OrderMailRenderer
{
    /// <summary>Returns the mail, or an error with a reason for the user.</summary>
    public static OrderMailResult Render(OrderMailSettings settings, PendingOrder order)
    {
        try
        {
            using CancellationTokenSource timeout = new(TemplateText.MaxDuration);
            string body = TemplateText.Render(settings.Template, TemplateText.CreateContext(CreateVariables(settings, order), timeout.Token));
            return MailLink.Create(settings.Recipient, settings.Subject, body);
        }
        catch (TemplateTextException error)
        {
            return new ErrorMessage("Bestell-E-Mail", error.Message);
        }
    }

    private static ScriptObject CreateVariables(OrderMailSettings settings, PendingOrder order)
    {
        ScriptArray categories =
        [
            .. order.Spools.OrderBy(list => list.Category, ReadySpoolSorter.CategorySorter).Select(CreateCategory),
        ];
        return new ScriptObject(StringComparer.Ordinal)
               {
                   ["anrede"] = settings.Salutation,
                   ["datum"] = order.Time.ToLocalTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                   ["gesamt"] = order.Spools.SelectMany(list => list.Spools).Sum(spool => spool.Amount.Value),
                   ["kategorien"] = categories,
               };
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
}
