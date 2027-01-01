// ReSharper disable All

using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;

namespace CelloManager.UI.Tests;

/// <summary>Delivers a prepared state and records the requests.</summary>
internal sealed class FakeDatabaseCareManager : IDatabaseCareManager, IDisposable
{
    public BehaviorSubject<DatabaseCareStatus> Current { get; } = new(new DatabaseCareStatus());

    public ErrorMessage? Rejection { get; set; }

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>Delays the answer to the request to measure.</summary>
    public Task Measuring { get; set; } = Task.CompletedTask;

    public int Measurements { get; private set; }

    public List<EntityId> Runs { get; } = [];

    public IObservable<DatabaseCareStatus> Status => Current;

    public void Change(Func<DatabaseCareStatus, DatabaseCareStatus> change) => Current.OnNext(change(Current.Value));

    /// <summary>Ends the compaction that was started last.</summary>
    public void Finish(long gain, params CompactionFailure[] failures)
        => Change(status => status with { IsCompacting = false, LastCompaction = new CompactionResult(Runs[^1], gain, [.. failures]) });

    public async Task Measure()
    {
        Measurements++;
        await Measuring;
        if(RequestError is not null) throw RequestError;
    }

    public Task<ErrorMessage?> Compact(EntityId runId)
    {
        Runs.Add(runId);
        return RequestError is null ? Task.FromResult(Rejection) : Task.FromException<ErrorMessage?>(RequestError);
    }

    public void Dispose() => Current.Dispose();
}
