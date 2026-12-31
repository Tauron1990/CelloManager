using ColloManager.Services.Data;
using DynamicData;

namespace ColloManager.Services.Logic.Logging;

/// <summary>Keeps the latest entries in memory and drops the oldest ones. Safe for use by several threads.</summary>
public sealed class LogBuffer
{
    public const int MaxEntries = 100;

    private readonly SourceCache<LogEntry, EntityId> _entries = new(entry => entry.Id);

    // Only used inside Edit, which lets one caller in at a time.
    private readonly Queue<EntityId> _order = new();

    public IObservable<IChangeSet<LogEntry, EntityId>> Connect() => _entries.Connect();

    public void Add(LogEntry entry)
        => _entries.Edit(cache =>
                         {
                             cache.AddOrUpdate(entry);
                             _order.Enqueue(entry.Id);
                             while (_order.Count > MaxEntries)
                             {
                                 cache.RemoveKey(_order.Dequeue());
                             }
                         });
}
