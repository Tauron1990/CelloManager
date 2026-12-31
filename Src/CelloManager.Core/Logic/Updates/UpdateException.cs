namespace CelloManager.Core.Logic.Updates;

/// <summary>An installation cannot be completed; the message is shown to the user.</summary>
public sealed class UpdateException(string message, Exception? innerException = null) : Exception(message, innerException);
