using System.Reactive.Concurrency;
using System.Reactive.Linq;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Logging;
using DynamicData;

namespace CelloManager.Core.Logic.Logging;

/// <summary>Must not use a logger itself: the logging system depends on this class.</summary>
public sealed class ServerLogManager : IServerLogManager
{
    public const int MaxEntries = LogBuffer.MaxEntries;

    private static readonly TimeSpan BatchTime = TimeSpan.FromMilliseconds(250);

    private readonly LogBuffer _entries = new();

    // Batches send bursts together. ObserveOn keeps slow subscribers, and those that log themselves, from blocking a thread that logs.
    public IObservable<IChangeSet<LogEntry, EntityId>> Entries => _entries.Connect().Batch(BatchTime).ObserveOn(Scheduler.Default);

    public void Add(LogEntry entry) => _entries.Add(entry);
}
