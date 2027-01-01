using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Text.Json;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using DynamicData;
using DynamicData.Kernel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Data;

/// <summary>Stores the feedback. The cache changes only after the database, so that no browser shows what was not stored.</summary>
public sealed class FeedbackRepository(
    [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher,
    DataOperationManager manager,
    ILogger<FeedbackRepository> logger) : IDisposable
{
    private readonly SourceCache<FeedbackEntry, EntityId> _entries = new(entry => entry.Id);
    private readonly SemaphoreSlim _mutationGate = new(1, 1);
    private readonly IOperatorProvider<FeedbackEntry> _operations = manager.CreateOperations<FeedbackEntry, FeedbackDb>(errorDispatcher, db => db.Feedback, ToDatabase);

    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries => _entries.Connect().ObserveOn(Scheduler.Default);

    public IReadOnlyList<FeedbackEntry> GetAll() => [.. _entries.Items];

    public async Task Init()
    {
        IEnumerable<FeedbackDb> rows = await manager.Query(db => db.Feedback, query => query).ConfigureAwait(false);
        _entries.AddOrUpdate(rows.Select(FromDatabase));
    }

    /// <summary>
    ///     Adds the feedback. A repeated one is not stored again; another one with a used id receives a new id. Returns false
    ///     if nothing was added.
    /// </summary>
    public async Task<bool> Add(FeedbackEntry entry)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            Optional<FeedbackEntry> existing = _entries.Lookup(entry.Id);
            if(existing.HasValue && IsSame(existing.Value, entry))
            {
                return false;
            }

            await Store(existing.HasValue ? entry with { Id = EntityId.CreateNew() } : entry).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    /// <summary>Changes the current state of the feedback. Returns false if it does not exist.</summary>
    public async Task<bool> Change(EntityId id, Func<FeedbackEntry, FeedbackEntry> change)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            Optional<FeedbackEntry> existing = _entries.Lookup(id);
            if(!existing.HasValue)
            {
                return false;
            }

            await Store(change(existing.Value)).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    /// <summary>Deletes everything that matches, as one operation, and returns the number.</summary>
    public async Task<int> Remove(Func<FeedbackEntry, bool> filter)
    {
        await _mutationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            FeedbackEntry[] removed = [.. _entries.Items.Where(filter)];
            if(removed.Length == 0)
            {
                return 0;
            }

            DatabaseWorkitem workItem = new(
                db =>
                {
                    db.Feedback.RemoveRange(removed.Select(ToDatabase));
                    return Task.CompletedTask;
                },
                errorDispatcher.Send);
            await manager.RunItem(workItem).ConfigureAwait(false);
            _entries.Remove(removed.Select(entry => entry.Id));
            return removed.Length;
        }
        finally
        {
            _mutationGate.Release();
        }
    }

    public void Dispose()
    {
        _entries.Dispose();
        _mutationGate.Dispose();
    }

    private async Task Store(FeedbackEntry entry)
    {
        await _operations.AddOrUpdate(_entries.Lookup, entry).ConfigureAwait(false);
        _entries.AddOrUpdate(entry);
    }

    private static bool IsSame(FeedbackEntry first, FeedbackEntry second)
        => (first.Kind, first.Text, first.Name) == (second.Kind, second.Text, second.Name);

    private static FeedbackDb ToDatabase(FeedbackEntry entry)
        => new()
           {
               Id = entry.Id.Value.ToString("D"),
               Kind = (int)entry.Kind,
               Text = entry.Text,
               Name = entry.Name,
               Time = entry.Time,
               Context = JsonSerializer.Serialize(entry.Context, SerializerContext.Instance.FeedbackContext),
               State = (int)entry.State,
               Answer = entry.Answer,
               Closed = entry.Closed,
           };

    private FeedbackEntry FromDatabase(FeedbackDb row)
        => new(
            EntityId.From(Guid.Parse(row.Id)),
            (FeedbackKind)row.Kind,
            row.Text,
            row.Name,
            row.Time,
            ReadContext(row),
            (FeedbackState)row.State,
            row.Answer,
            row.Closed);

    // Unreadable details must not keep the server from starting.
    private FeedbackContext ReadContext(FeedbackDb row)
    {
        try
        {
            if(JsonSerializer.Deserialize(row.Context, SerializerContext.Instance.FeedbackContext) is { } context && context.IsComplete())
            {
                return context;
            }
        }
        catch (JsonException)
        {
            // Reported below.
        }

        logger.LogWarning(new EventId(13005, "FeedbackDetailsUnreadable"), "The technical details of the feedback {FeedbackId} are unreadable", row.Id);
        return new FeedbackContext(string.Empty, string.Empty, string.Empty, string.Empty, []);
    }
}
