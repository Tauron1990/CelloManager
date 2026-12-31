using System.Globalization;
using System.Text.RegularExpressions;

namespace CelloManager.Core.Logic.Updates;

/// <summary>What differs between the systems that the server runs on.</summary>
public sealed partial class ServerPlatform
{
    private readonly Regex _scriptNumber;

    private ServerPlatform(string runtime, string executableName, string startScriptName, Regex scriptNumber)
    {
        Runtime = runtime;
        ExecutableName = executableName;
        StartScriptName = startScriptName;
        _scriptNumber = scriptNumber;
    }

    public static ServerPlatform Windows { get; } = new("win-x64", "CelloManager.UI.Hosting.exe", "CelloManager starten.cmd", WindowsScriptNumber());

    public static ServerPlatform Linux { get; } = new("linux-x64", "CelloManager.UI.Hosting", "cellomanager-starten.sh", LinuxScriptNumber());

    /// <summary>The system of this process; in the browser it says nothing about the server.</summary>
    public static ServerPlatform Current { get; } = OperatingSystem.IsWindows() ? Windows : Linux;

    /// <summary>End of the name of the ZIP.</summary>
    public string Runtime { get; }

    public string ExecutableName { get; }

    public string StartScriptName { get; }

    /// <summary>Returns the number that a start script contains, or null if it has none.</summary>
    public int? ReadScriptNumber(string script)
        => _scriptNumber.Match(script) is { Success: true } match ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    [GeneratedRegex(@"^set ""CELLOMANAGER_STARTSKRIPT=(\d{1,6})""\s*$", RegexOptions.Multiline, 1000)]
    private static partial Regex WindowsScriptNumber();

    [GeneratedRegex(@"^CELLOMANAGER_STARTSKRIPT=(\d{1,6})\s*$", RegexOptions.Multiline, 1000)]
    private static partial Regex LinuxScriptNumber();
}
