namespace ColloManager.Services.Logic.Https;

/// <summary>
///     Everybody may read the state. All changes are only possible on the PC of the server; the server checks this with every
///     change. Turning HTTPS on or off and another port take effect with a restart, everything else at once.
/// </summary>
public interface IHttpsManager
{
    /// <summary>The current state, delivered at once to every subscriber.</summary>
    IObservable<HttpsStatus> Status { get; }

    /// <summary>Checks the input, turns HTTPS on or changes its certificate, and restarts the server if necessary and possible.</summary>
    Task<HttpsResult> TurnOn(HttpsInput input);

    /// <summary>Turns HTTPS off and allows HTTP for all computers again.</summary>
    Task<HttpsResult> TurnOff();

    /// <summary>Allows or forbids HTTP for other computers. It can only be forbidden while HTTPS is running.</summary>
    Task<HttpsResult> SetAllowHttp(bool isAllowed);

    /// <summary>Replaces the root certificate. Every PC has to be set up again afterwards.</summary>
    Task<HttpsResult> CreateRootCertificate();
}
