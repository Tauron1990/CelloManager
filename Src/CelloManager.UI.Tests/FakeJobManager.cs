// ReSharper disable All

using System.Collections.Immutable;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Jobs;

namespace CelloManager.UI.Tests;

/// <summary>Keeps jobs in memory and answers like the server does, but without checking versions.</summary>
internal sealed class FakeJobManager : IJobManager, IDisposable
{
    private readonly ReplaySubject<JobList> _list = new(1);

    public FakeJobManager()
    {
        Current.OnNext(JobRetention.Default);
        CurrentFinishing.OnNext(FinishingList.Empty);
        CurrentConsumption.OnNext(ConsumptionSettings.Default);
    }

    public ImmutableList<Job> Stored { get; private set; } = [];

    public ReplaySubject<JobRetention> Current { get; } = new(1);

    /// <summary>The types of finishing; a new value is like a change by another browser.</summary>
    public ReplaySubject<FinishingList> CurrentFinishing { get; } = new(1);

    /// <summary>The surcharge for waste; a new value is like a change by another browser.</summary>
    public ReplaySubject<ConsumptionSettings> CurrentConsumption { get; } = new(1);

    /// <summary>False before the server has sent the surcharge.</summary>
    public bool SendsConsumption { get; set; } = true;

    /// <summary>Lets saving the surcharge fail like invalid input.</summary>
    public ErrorMessage? ConsumptionRejection { get; set; }

    public List<ConsumptionSettings> SavedConsumption { get; } = [];

    /// <summary>False before the server has sent the types of finishing.</summary>
    public bool SendsFinishing { get; set; } = true;

    /// <summary>Lets saving the types of finishing fail like invalid input.</summary>
    public ErrorMessage? FinishingRejection { get; set; }

    public List<FinishingList> SavedFinishing { get; } = [];

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>Replaces the answer to a changing request, which then changes nothing.</summary>
    public JobResult? Result { get; set; }

    /// <summary>Delays the answers to saving.</summary>
    public TaskCompletionSource? SaveGate { get; set; }

    /// <summary>Saves, but loses the answer.</summary>
    public bool LoseAnswer { get; set; }

    public int Expiring { get; set; }

    public DateTimeOffset Now { get; set; } = new(2027, 1, 8, 12, 0, 0, TimeSpan.Zero);

    public List<SaveJobRequest> Created { get; } = [];

    public List<SaveJobRequest> Updated { get; } = [];

    public List<EntityId> Deleted { get; } = [];

    public List<int> Requested { get; } = [];

    public List<JobRetention> Saved { get; } = [];

    public IObservable<JobList> Jobs => _list;

    public IObservable<JobRetention> Retention => Current;

    public IObservable<FinishingList> Finishing => SendsFinishing ? CurrentFinishing : Observable.Never<FinishingList>();

    public IObservable<ConsumptionSettings> Consumption => SendsConsumption ? CurrentConsumption : Observable.Never<ConsumptionSettings>();

    public void Dispose()
    {
        _list.Dispose();
        Current.Dispose();
        CurrentFinishing.Dispose();
        CurrentConsumption.Dispose();
    }

    /// <summary>Replaces all jobs like a change by another browser.</summary>
    public void Publish(params IEnumerable<Job> jobs)
    {
        Stored = [.. jobs];
        _list.OnNext(new JobList(Stored.FindAll(job => job.IsOpen), EntityId.CreateNew()));
    }

    public Task<JobResult> Create(SaveJobRequest request) => Save(Created, request);

    public Task<JobResult> Update(SaveJobRequest request) => Save(Updated, request);

    public Task<JobResult> CompletePart(EntityId job, EntityId part) => Change(job, part, Now);

    public Task<JobResult> ReopenPart(EntityId job, EntityId part) => Change(job, part, null);

    public Task<bool> Delete(EntityId job)
    {
        if(RequestError is not null)
        {
            return Task.FromException<bool>(RequestError);
        }

        Deleted.Add(job);
        bool exists = Stored.Exists(stored => stored.Id == job);
        Publish(Stored.RemoveAll(stored => stored.Id == job));
        return Task.FromResult(exists);
    }

    public Task<CompletedJobs> GetCompleted(int count)
    {
        Requested.Add(count);
        if(RequestError is not null)
        {
            return Task.FromException<CompletedJobs>(RequestError);
        }

        ImmutableList<Job> completed = [.. Stored.Where(job => !job.IsOpen).OrderByDescending(job => job.Completed)];
        return Task.FromResult(new CompletedJobs([.. completed.Take(count)], completed.Count > count));
    }

    public Task<ErrorMessage?> SaveRetention(JobRetention retention)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        Saved.Add(retention);
        Current.OnNext(retention);
        return Task.FromResult<ErrorMessage?>(null);
    }

    public Task<ErrorMessage?> SaveFinishing(FinishingList list)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        if(FinishingRejection is not null)
        {
            return Task.FromResult<ErrorMessage?>(FinishingRejection);
        }

        SavedFinishing.Add(list);
        CurrentFinishing.OnNext(list);
        return Task.FromResult<ErrorMessage?>(null);
    }

    public Task<ErrorMessage?> SaveConsumption(ConsumptionSettings settings)
    {
        if(RequestError is not null)
        {
            return Task.FromException<ErrorMessage?>(RequestError);
        }

        if(ConsumptionRejection is not null)
        {
            return Task.FromResult<ErrorMessage?>(ConsumptionRejection);
        }

        SavedConsumption.Add(settings);
        CurrentConsumption.OnNext(settings);
        return Task.FromResult<ErrorMessage?>(null);
    }

    public Task<int> CountExpiring(JobRetention retention)
        => RequestError is null ? Task.FromResult(Expiring) : Task.FromException<int>(RequestError);

    private async Task<JobResult> Save(List<SaveJobRequest> requests, SaveJobRequest request)
    {
        requests.Add(request);
        if(SaveGate is not null)
        {
            await SaveGate.Task;
        }

        if(RequestError is not null)
        {
            throw RequestError;
        }

        if(Result is not null)
        {
            return Result;
        }

        Job saved = Finish(Stored.Find(job => job.Id == request.Job.Id) is { } old
                               ? request.Job with { Parts = request.Job.Parts.ConvertAll(part => part with { Completed = old.Parts.Find(before => before.Id == part.Id)?.Completed }) }
                               : request.Job);
        Publish([.. Stored.Where(job => job.Id != saved.Id), saved]);
        return LoseAnswer ? throw new HttpRequestException("Die Antwort ging verloren.") : JobResult.Done(!saved.IsOpen);
    }

    private Task<JobResult> Change(EntityId id, EntityId part, DateTimeOffset? completed)
    {
        if(RequestError is not null)
        {
            return Task.FromException<JobResult>(RequestError);
        }

        if(Result is not null || Stored.Find(job => job.Id == id) is not { } job)
        {
            return Task.FromResult(Result ?? JobResult.NotFound);
        }

        Job changed = Finish(job with { Parts = job.Parts.ConvertAll(old => old.Id == part ? old with { Completed = completed } : old) });
        Publish(Stored.Replace(job, changed));
        return Task.FromResult(JobResult.Done(!changed.IsOpen));
    }

    private Job Finish(Job job) => job with { Completed = job.Parts.TrueForAll(part => !part.IsOpen) ? job.Completed ?? Now : null };
}
