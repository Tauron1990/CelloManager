using ColloManager.Services.Data;
using DynamicData;

namespace ColloManager.Services.Logic.Logging;

/// <summary>The latest warnings and errors of the server. They are kept in memory only.</summary>
public interface IServerLogManager
{
    IObservable<IChangeSet<LogEntry, EntityId>> Entries { get; }
}
