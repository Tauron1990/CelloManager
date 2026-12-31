namespace ColloManager.Services.Logic.Updates;

public enum UpdateObstacle
{
    None = 0,

    /// <summary>Nothing would start the new version after the server has ended.</summary>
    NotStartedByScript = 1,

    /// <summary>The release needs a newer start script, which an update never replaces.</summary>
    StartScriptOutdated = 2,
}
