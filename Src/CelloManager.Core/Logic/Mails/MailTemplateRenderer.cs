using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Mails;

namespace CelloManager.Core.Logic.Mails;

/// <summary>Turns a mail template and the input of its form into a mail. It expects templates that fulfill the rules.</summary>
public static class MailTemplateRenderer
{
    /// <summary>Returns the mail, or an error with a reason for the user.</summary>
    public static OrderMailResult Render(MailTemplate template, MailInput input, DateOnly today) => throw new NotImplementedException();

    /// <summary>Tries the template with sample values, with all fields and without the optional ones. Returns the mail with all fields, or an error.</summary>
    public static MailPreviewResult Preview(MailTemplate template, DateOnly today) => throw new NotImplementedException();
}
