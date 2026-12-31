namespace ColloManager.Services.Logic.Updates;

/// <param name="InstalledVersion">Version of the running server, for example 2.2.0.</param>
/// <param name="Available">The latest release if it is newer than the installed version.</param>
/// <param name="Obstacle">Why the available release cannot be installed by the server.</param>
/// <param name="LastCheck">Time of the last request in UTC, successful or not.</param>
/// <param name="CheckError">Why the last check failed; the other values keep the last known result.</param>
/// <param name="Step">Current step of a running installation.</param>
/// <param name="Progress">Percentage of the download.</param>
/// <param name="InstallError">Why the last installation was cancelled before the restart.</param>
/// <param name="LastUpdate">Result of the last update that reached the restart.</param>
/// <param name="StartScriptName">
///     Name of the start script on the system of the server. Versions that do not send it only run on Windows.
/// </param>
public sealed record UpdateStatus(
    string InstalledVersion,
    UpdateRelease? Available = null,
    UpdateObstacle Obstacle = UpdateObstacle.None,
    DateTimeOffset? LastCheck = null,
    string? CheckError = null,
    UpdateStep Step = UpdateStep.None,
    int Progress = 0,
    string? InstallError = null,
    UpdateResult? LastUpdate = null,
    string StartScriptName = "CelloManager starten.cmd");
