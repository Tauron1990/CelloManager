using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Feedback;
using DynamicData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Data;

/// <summary>Stores the feedback. The cache changes only after the database, so that no browser shows what was not stored.</summary>
#pragma warning disable CS9113 // Used by the implementation.
public sealed class FeedbackRepository(
    [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher,
    DataOperationManager manager,
    ILogger<FeedbackRepository> logger) : IDisposable
#pragma warning restore CS9113
{
    public IObservable<IChangeSet<FeedbackEntry, EntityId>> Entries => throw new NotImplementedException();

    public IReadOnlyList<FeedbackEntry> GetAll() => throw new NotImplementedException();

    public Task Init() => throw new NotImplementedException();

    /// <summary>
    ///     Adds the feedback. A repeated one is not stored again; another one with a used id receives a new id. Returns false
    ///     if nothing was added.
    /// </summary>
    public Task<bool> Add(FeedbackEntry entry) => throw new NotImplementedException();

    /// <summary>Changes the current state of the feedback. Returns false if it does not exist.</summary>
    public Task<bool> Change(EntityId id, Func<FeedbackEntry, FeedbackEntry> change) => throw new NotImplementedException();

    /// <summary>Deletes everything that matches, as one operation, and returns the number.</summary>
    public Task<int> Remove(Func<FeedbackEntry, bool> filter) => throw new NotImplementedException();

    public void Dispose()
    {
        // Nothing to release yet.
    }
}
