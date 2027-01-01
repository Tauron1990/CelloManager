using ColloManager.Services.Logic.Https;

namespace CelloManager.Core.Logic.Https;

/// <summary>A problem whose message is meant for the user. It never contains a key or password.</summary>
public sealed class HttpsException(string message, HttpsField field = HttpsField.None, Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The input to which the problem belongs.</summary>
    public HttpsField Field { get; } = field;
}
