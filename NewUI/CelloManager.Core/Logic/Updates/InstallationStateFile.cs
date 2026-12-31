namespace CelloManager.Core.Logic.Updates;

/// <summary>
///     The file Versionen\aktiv.txt. Its first line is the version that the start script starts, its second line the complete
///     state as JSON. Different versions of the program read and write it, so its format must stay compatible.
/// </summary>
public sealed class InstallationStateFile(string rootDirectory)
{
    public const string FileName = "aktiv.txt";

    /// <summary>Returns null if the file is missing or names no version. Without readable JSON only the active version is known.</summary>
    public InstallationState? Read() => throw new NotImplementedException();

    /// <summary>Replaces the file in one step, so that a power failure leaves either the old or the new state.</summary>
    public void Write(InstallationState state) => throw new NotImplementedException();
}
