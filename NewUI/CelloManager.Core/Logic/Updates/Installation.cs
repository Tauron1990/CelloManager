using System.Globalization;
using System.Text.RegularExpressions;

namespace CelloManager.Core.Logic.Updates;

/// <summary>An installation folder with the start script and one folder per version.</summary>
/// <param name="RootDirectory">Folder of the start script.</param>
/// <param name="Version">Name of the version folder that contains the running program.</param>
/// <param name="StartScript">Number of the start script that started the program; 0 if it was started in another way.</param>
public sealed partial record Installation(string RootDirectory, string Version, int StartScript)
{
    public const string VersionsFolder = "Versionen";
    public const string ExecutableName = "CelloManager.UI.Hosting.exe";
    public const string StartScriptName = "CelloManager starten.cmd";

    /// <summary>Set by the start script to its own number.</summary>
    public const string StartScriptVariable = "CELLOMANAGER_STARTSKRIPT";

    /// <summary>Set by the supervisor for the first start of a new version.</summary>
    public const string FirstStartVariable = "CELLOMANAGER_ERSTSTART";

    public string VersionsDirectory => Path.Combine(RootDirectory, VersionsFolder);

    /// <summary>Settings of the user, which apply to all versions.</summary>
    public string SettingsFile => Path.Combine(RootDirectory, "appsettings.json");

    public string LogDirectory => Path.Combine(RootDirectory, "Log");

    /// <summary>Returns null if the program does not run from a version folder.</summary>
    /// <param name="baseDirectory">Folder of the running program.</param>
    /// <param name="startScript">Value of <see cref="StartScriptVariable" />.</param>
    public static Installation? Detect(string baseDirectory, string? startScript)
    {
        DirectoryInfo directory = new(Path.TrimEndingDirectorySeparator(Path.GetFullPath(baseDirectory)));
        if(!IsVersion(directory.Name)
        || directory.Parent is not { Parent: { } root } versions
        || !string.Equals(versions.Name, VersionsFolder, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        int number = int.TryParse(startScript, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
        return new Installation(root.FullName, directory.Name, number);
    }

    /// <summary>Accepts only plain numbers with three parts, so that a version is always a safe folder name.</summary>
    public static bool IsVersion(string? text) => text is not null && VersionPattern().IsMatch(text);

    public string GetVersionDirectory(string version) => Path.Combine(VersionsDirectory, version);

    [GeneratedRegex(@"\A\d{1,9}\.\d{1,9}\.\d{1,9}\z", RegexOptions.None, 1000)]
    private static partial Regex VersionPattern();
}
