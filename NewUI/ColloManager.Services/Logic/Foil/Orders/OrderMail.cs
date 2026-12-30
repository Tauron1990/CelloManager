namespace ColloManager.Services.Logic.Foil.Orders;

/// <summary>A rendered order mail that the user sends with the own mail program.</summary>
/// <param name="Recipient">The address, or empty.</param>
/// <param name="Subject">The subject.</param>
/// <param name="Body">The complete text with line feeds as line endings.</param>
/// <param name="Link">The mailto link.</param>
/// <param name="IsBodyInLink">False if the text would make the link too long, so that the link contains only recipient and subject.</param>
public sealed record OrderMail(string Recipient, string Subject, string Body, string Link, bool IsBodyInLink);
