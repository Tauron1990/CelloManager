using ColloManager.Services.Logic.Databases;

namespace CelloManager.Core.Data;

#pragma warning disable CS9113
/// <summary>A database file of the server and the care that it needs. Register every database here, so that it is included.</summary>
/// <param name="path">Path of the file.</param>
/// <param name="access">Runs an action when nothing else of the server uses the database.</param>
public sealed class ServerDatabase(string path, Func<Func<Task>, Task> access)
#pragma warning restore CS9113
{
    public string Name => throw new NotImplementedException();

    public string Directory => throw new NotImplementedException();

    public Task<DatabaseUsage> Measure() => throw new NotImplementedException();

    /// <summary>Updates the statistics with which SQLite plans queries, for every table that needs it.</summary>
    public Task Optimize() => throw new NotImplementedException();

    /// <summary>Writes the file again without empty space and returns by how many bytes it became smaller.</summary>
    public Task<long> Compact() => throw new NotImplementedException();
}
