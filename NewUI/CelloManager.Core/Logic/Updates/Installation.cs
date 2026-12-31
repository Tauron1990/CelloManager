namespace CelloManager.Core.Logic.Updates;

/// <summary>An installation folder with the start script and one folder per version.</summary>
/// <param name="RootDirectory">Folder of the start script.</param>
/// <param name="Version">Name of the version folder that contains the running program.</param>
/// <param name="StartScript">Number of the start script that started the program; 0 if it was started in another way.</param>
public sealed record Installation(string RootDirectory, string Version, int StartScript)
{
    public const string VersionsFolder = "Versionen";
    public const string ExecutableName = "CelloManager.UI.Hosting.exe";
    public const string StartScriptName = "CelloManager starten.cmd";

    /// <summary>Set by the start script to its own number.</summary>
    public const string StartScriptVariable = "CELLOMANAGER_STARTSKRIPT";

    /// <summary>Set by the supervisor for the first start of a new version.</summary>
    public const string FirstStartVariable = "CELLOMANAGER_ERSTSTART";

    /// <summary>Returns null if the program does not run from a version folder.</summary>
    /// <param name="baseDirectory">Folder of the running program.</param>
    /// <param name="startScript">Value of <see cref="StartScriptVariable" />.</param>
    public static Installation? Detect(string baseDirectory, string? startScript) => throw new NotImplementedException();
}
