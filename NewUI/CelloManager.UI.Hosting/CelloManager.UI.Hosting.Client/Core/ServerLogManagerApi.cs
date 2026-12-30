using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;
using DynamicData;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class ServerLogManagerApi(IEventApi events) : IServerLogManager
{
    public IObservable<IChangeSet<LogEntry, EntityId>> Entries => events.ServerLog;
}
