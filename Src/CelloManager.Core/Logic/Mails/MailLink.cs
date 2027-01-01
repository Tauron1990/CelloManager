using ColloManager.Services.Logic.Foil.Orders;
using obo.MailtoBuilder;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Creates the <c>mailto:</c> links of mails.</summary>
internal static class MailLink
{
    /// <summary>Longer links are cut or ignored by some browsers and mail programs.</summary>
    public const int MaxLength = 2000;

    /// <summary>The link omits the body if it would be too long.</summary>
    public static OrderMail Create(string recipient, string subject, string body)
    {
        try
        {
            MailtoBuilder builder = MailtoBuilder.Create().SetSubject(subject);
            if(recipient.Length > 0)
            {
                builder.AddRecipient(recipient);
            }

            string link = builder.SetBody(body).Build();
            return link.Length <= MaxLength
                ? new OrderMail(recipient, subject, body, link, true)
                : new OrderMail(recipient, subject, body, builder.ClearBody().Build(), false);
        }
        catch (ArgumentException error)
        {
            // The builder rejects control characters, which a template can produce.
            throw new TemplateTextException($"Der Link kann nicht erstellt werden: {error.Message}", error);
        }
    }

    public static bool IsValidRecipient(string recipient)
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
}
