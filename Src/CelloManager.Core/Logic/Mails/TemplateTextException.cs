namespace CelloManager.Core.Logic.Mails;

/// <summary>A text of a mail could not be created. The message is meant for the user.</summary>
public sealed class TemplateTextException(string message, Exception? innerException = null) : Exception(message, innerException);
