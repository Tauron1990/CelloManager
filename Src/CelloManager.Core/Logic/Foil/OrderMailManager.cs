using System.Reactive.Linq;
using CelloManager.Core.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData.Kernel;
using Microsoft.Extensions.Logging;
using obo.MailtoBuilder;

namespace CelloManager.Core.Logic.Foil;

/// <summary>Stores the settings of the order mail and renders it. Addresses and texts are never logged.</summary>
public sealed class OrderMailManager(OptionsRepository options, SpoolRepository spools, ILogger<OrderMailManager> logger) : IOrderMailManager
{
    /// <summary>The key of the stored settings; changing it loses them.</summary>
    public const string OptionKey = "OrderMail";

    private const string ErrorName = "Bestell-E-Mail";

    // Covers several categories and foils, so that a wrong name inside the loops is found when saving.
    private static readonly PendingOrder SampleOrder = PendingOrder.New(
        [SpoolData.New("50", "Matt", 0, 3), SpoolData.New("70", "Matt", 0, 4), SpoolData.New("60", "Glanz", 0, 1)],
        spool => spool.NeedAmount);

    public IObservable<OrderMailSettings> Settings => options.Watch(OptionKey).Select(Read).DistinctUntilChanged();

    public async Task<ErrorMessage?> SaveSettings(OrderMailSettings settings)
    {
        string? problem = Validate(settings);
        if(problem is null && OrderMailRenderer.Render(settings, SampleOrder) is ErrorMessage error)
        {
            problem = error.Message;
        }

        if(problem is not null)
        {
            logger.LogDebug(new EventId(6001, "OrderMailSettingsRejected"), "The settings of the order mail were rejected because they are invalid");
            return new ErrorMessage(ErrorName, problem);
        }

        await options.AddOrUpdate(OptionKey, settings, SerializerContext.Instance.OrderMailSettings).ConfigureAwait(false);
        logger.LogInformation(new EventId(6000, "OrderMailSettingsSaved"), "The settings of the order mail were saved");
        return null;
    }

    public async Task<OrderMailResult> CreateMail(EntityId orderId)
    {
        Optional<PendingOrder> order = spools.LookUpOrder(orderId);
        if(!order.HasValue)
        {
            return new ErrorMessage(ErrorName, "Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.");
        }

        OrderMailResult result = OrderMailRenderer.Render(await Settings.FirstAsync(), order.Value);
        if(result is ErrorMessage)
        {
            logger.LogWarning(new EventId(6003, "OrderMailFailed"), "The mail of an order could not be created with the current template");
        }

        return result;
    }

    private static string? Validate(OrderMailSettings settings)
    {
        if(string.IsNullOrWhiteSpace(settings.Subject) || settings.Subject.Length > OrderMailSettings.MaxLineLength || settings.Subject.Any(char.IsControl))
        {
            return $"Der Betreff muss einzeilig sein und 1 bis {OrderMailSettings.MaxLineLength} Zeichen haben.";
        }

        if(settings.Salutation.Length > OrderMailSettings.MaxLineLength)
        {
            return $"Die Anrede darf höchstens {OrderMailSettings.MaxLineLength} Zeichen haben.";
        }

        if(string.IsNullOrWhiteSpace(settings.Template) || settings.Template.Length > OrderMailSettings.MaxTemplateLength)
        {
            return $"Die Textvorlage muss 1 bis {OrderMailSettings.MaxTemplateLength} Zeichen haben.";
        }

        return IsValidRecipient(settings.Recipient) ? null : "Der Empfänger muss leer oder genau eine gültige E-Mail-Adresse sein.";
    }

    private static bool IsValidRecipient(string recipient)
    {
        if(recipient.Length == 0)
        {
            return true;
        }

        try
        {
            _ = MailtoBuilder.Create().AddRecipient(recipient);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // An error must not leave the stream, because it would end the event connection of the browser.
    private OrderMailSettings Read(Optional<OptionEntry> entry)
    {
        if(!entry.HasValue)
        {
            return OrderMailSettings.Default;
        }

        try
        {
            // Properties missing in the JSON are null in spite of their type.
            if(entry.Value.Deserialize(SerializerContext.Instance.OrderMailSettings) is { Recipient: not null, Subject: not null, Salutation: not null, Template: not null } settings)
            {
                return settings;
            }

            logger.LogWarning(new EventId(6002, "OrderMailSettingsUnreadable"), "The stored settings of the order mail are incomplete; the default settings are used");
        }
        catch (Exception error)
        {
            logger.LogWarning(new EventId(6002, "OrderMailSettingsUnreadable"), error, "The stored settings of the order mail are unreadable; the default settings are used");
        }

        return OrderMailSettings.Default;
    }
}
