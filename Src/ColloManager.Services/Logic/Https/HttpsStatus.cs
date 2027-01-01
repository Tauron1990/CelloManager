namespace ColloManager.Services.Logic.Https;

/// <param name="State">State of the running server.</param>
/// <param name="Settings">The settings, which may need a restart.</param>
/// <param name="Address">Address for other computers; null while HTTPS is off.</param>
/// <param name="Problem">Why HTTPS is faulted, or what is wrong although it is running.</param>
/// <param name="Certificate">The certificate in use; null without a usable one.</param>
/// <param name="Expiry">Set from 30 days before the end if somebody has to do something.</param>
/// <param name="IsFixed">Whether the settings come from the configuration of the server and cannot be changed here.</param>
/// <param name="CanRestart">Whether the server can restart by itself.</param>
/// <param name="Restart">Whether the settings wait for a restart.</param>
public sealed record HttpsStatus(
    HttpsState State,
    HttpsSettings Settings,
    string? Address = null,
    string? Problem = null,
    HttpsCertificate? Certificate = null,
    HttpsExpiry? Expiry = null,
    bool IsFixed = false,
    bool CanRestart = false,
    HttpsRestart Restart = HttpsRestart.None);
