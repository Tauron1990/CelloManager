namespace CelloManager.Core.Logic.Updates;

/// <summary>What differs between the systems that the server runs on.</summary>
public sealed class ServerPlatform
{
    private ServerPlatform()
    {
    }

    public static ServerPlatform Windows { get; } = new();

    public static ServerPlatform Linux { get; } = new();

    /// <summary>The system of this process; in the browser it says nothing about the server.</summary>
    public static ServerPlatform Current { get; } = OperatingSystem.IsWindows() ? Windows : Linux;

    /// <summary>End of the name of the ZIP.</summary>
    public string Runtime => throw new NotImplementedException();

    public string ExecutableName => throw new NotImplementedException();

    public string StartScriptName => throw new NotImplementedException();

    /// <summary>Returns the number that a start script contains, or null if it has none.</summary>
    public int? ReadScriptNumber(string script) => throw new NotImplementedException();
}
