// ReSharper disable All

using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;
using DynamicData;

namespace CelloManager.UI.Tests;

/// <summary>Keeps the server entries in memory.</summary>
internal sealed class FakeServerLogManager : IServerLogManager, IDisposable
{
    public SourceCache<LogEntry, EntityId> Log { get; } = new(entry => entry.Id);

    public IObservable<IChangeSet<LogEntry, EntityId>> Entries => Log.Connect();

    public void Dispose() => Log.Dispose();
}
