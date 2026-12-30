using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;
using DynamicData;

namespace CelloManager.Core.Logic.Logging;

public sealed class ServerLogManager : IServerLogManager
{
    public const int MaxEntries = 100;

    public IObservable<IChangeSet<LogEntry, EntityId>> Entries => throw new NotImplementedException();

    public void Add(LogEntry entry) => throw new NotImplementedException();
}
