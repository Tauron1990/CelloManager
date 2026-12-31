using System.Text;
using System.Text.Json;

namespace CelloManager.Core.Logic.Updates;

/// <summary>
///     The file Versionen\aktiv.txt. Its first line is the version that the start script starts, its second line the complete
///     state as JSON. Different versions of the program read and write it, so its format must stay compatible.
/// </summary>
public sealed class InstallationStateFile(string rootDirectory)
{
    public const string FileName = "aktiv.txt";

    private readonly string _path = Path.Combine(rootDirectory, Installation.VersionsFolder, FileName);

    /// <summary>Returns null if the file is missing or names no version. Without readable JSON only the active version is known.</summary>
    public InstallationState? Read()
    {
        if(!File.Exists(_path)) return null;

        string[] lines = FileRetry.Run(() => File.ReadAllLines(_path));
        string? active = lines.FirstOrDefault()?.Trim();
        if(!Installation.IsVersion(active)) return null;

        // An installation by hand replaces the file, so the first line wins over the JSON.
        InstallationState? state = Deserialize(string.Concat(lines.Skip(1)));
        return state is null ? new InstallationState(active!) : state with { Active = active! };
    }

    /// <summary>Replaces the file in one step, so that a power failure leaves either the old or the new state.</summary>
    public void Write(InstallationState state)
    {
        string temporary = _path + ".tmp";
        using (FileStream stream = File.Create(temporary))
        {
            // The start script needs CR LF. The JSON has no line breaks.
            stream.Write(Encoding.UTF8.GetBytes($"{state.Active}\r\n{JsonSerializer.Serialize(state)}\r\n"));
            stream.Flush(true);
        }

        FileRetry.Run(() => File.Move(temporary, _path, true));
    }

    private static InstallationState? Deserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<InstallationState>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
