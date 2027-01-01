using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace CelloManager.Core.Logic.Https;

/// <summary>The settings with which the server starts.</summary>
/// <param name="Files">Folder of the certificates and the settings of the options.</param>
/// <param name="Settings">The settings that apply.</param>
/// <param name="IsFixed">Whether they come from the configuration, so that the options cannot change them.</param>
/// <param name="Problem">Why the stored settings cannot be used, or null.</param>
public sealed record HttpsStart(HttpsFiles Files, StoredHttpsSettings Settings, bool IsFixed = false, string? Problem = null)
{
    private const string Section = "Https";

    private static readonly string[] Names =
    [
        nameof(StoredHttpsSettings.Port),
        nameof(StoredHttpsSettings.CertificateFile),
        nameof(StoredHttpsSettings.KeyFile),
        nameof(StoredHttpsSettings.Password),
        nameof(StoredHttpsSettings.AllowHttp),
        "Enabled",
    ];

    /// <exception cref="InvalidOperationException">The configuration contains an invalid value. The server must not start then.</exception>
    public static HttpsStart Read(IConfiguration configuration, string databaseDirectory)
    {
        HttpsFiles files = new(databaseDirectory);
        IConfigurationSection section = configuration.GetSection(Section);
        if(Names.Any(name => section[name] is not null)) return new HttpsStart(files, ReadConfiguration(section), IsFixed: true);

        try
        {
            return new HttpsStart(files, files.ReadSettings() ?? new StoredHttpsSettings());
        }
        catch (HttpsException exception)
        {
            // Nobody knows what was set, so HTTP must not be opened by mistake.
            return new HttpsStart(files, new StoredHttpsSettings(IsEnabled: true, AllowHttp: false), Problem: exception.Message);
        }
    }

    private static StoredHttpsSettings ReadConfiguration(IConfigurationSection section)
    {
        StoredHttpsSettings defaults = new();
        return new StoredHttpsSettings(
            ReadSwitch(section, "Enabled", defaults.IsEnabled),
            ReadPort(section, nameof(StoredHttpsSettings.Port), defaults.Port),
            ReadText(section, nameof(StoredHttpsSettings.CertificateFile)),
            ReadText(section, nameof(StoredHttpsSettings.KeyFile)),
            ReadText(section, nameof(StoredHttpsSettings.Password)),
            ReadSwitch(section, nameof(StoredHttpsSettings.AllowHttp), defaults.AllowHttp));
    }

    private static string? ReadText(IConfigurationSection section, string name) => section[name] is { } text && !string.IsNullOrWhiteSpace(text) ? text : null;

    private static bool ReadSwitch(IConfigurationSection section, string name, bool standard)
    {
        if(section[name] is not { } text) return standard;

        return bool.TryParse(text, out bool value) ? value : throw CreateInvalid(name, text, "true und false");
    }

    private static int ReadPort(IConfigurationSection section, string name, int standard)
    {
        if(section[name] is not { } text) return standard;

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value is >= 1 and <= 65535
            ? value
            : throw CreateInvalid(name, text, "Zahlen von 1 bis 65535");
    }

    private static InvalidOperationException CreateInvalid(string name, string value, string allowed)
        => new($"Die Einstellung „{Section}:{name}“ hat den ungültigen Wert „{value}“. Erlaubt sind {allowed}.");
}
