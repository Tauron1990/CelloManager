using Microsoft.Extensions.Configuration;

namespace CelloManager.Core.Logic.Https;

/// <summary>The settings with which the server starts.</summary>
/// <param name="Files">Folder of the certificates and the settings of the options.</param>
/// <param name="Settings">The settings that apply.</param>
/// <param name="IsFixed">Whether they come from the configuration, so that the options cannot change them.</param>
/// <param name="Problem">Why the stored settings cannot be used, or null.</param>
public sealed record HttpsStart(HttpsFiles Files, StoredHttpsSettings Settings, bool IsFixed = false, string? Problem = null)
{
    /// <exception cref="InvalidOperationException">The configuration contains an invalid value. The server must not start then.</exception>
    public static HttpsStart Read(IConfiguration configuration, string databaseDirectory) => throw new NotImplementedException();
}
