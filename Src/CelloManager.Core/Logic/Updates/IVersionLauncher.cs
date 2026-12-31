namespace CelloManager.Core.Logic.Updates;

public interface IVersionLauncher
{
    /// <summary>Starts the version for the first time with the given arguments. Throws if the program cannot be started.</summary>
    IVersionProcess Start(string version, IReadOnlyList<string> arguments);
}
