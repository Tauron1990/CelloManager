using System.Collections.Immutable;
using System.Globalization;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using CelloManager.Core.Data.Converter;
using CelloManager.Data;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CelloManager.Core.Data;

/// <summary>Stores the jobs. It belongs to the spool repository, because renaming a foil changes the jobs as well.</summary>
public sealed class JobStore(DataOperationManager manager, ErrorDispatcher errorDispatcher, TimeProvider timeProvider) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ReplaySubject<JobList> _jobs = new(1);
    private EntityId _completedVersion = EntityId.CreateNew();

    /// <summary>What a change has touched, and so what has to be published.</summary>
    private enum Effect
    {
        None,
        OpenJobs,
        CompletedJobs,
    }

    public IObservable<JobList> Jobs => _jobs.ObserveOn(Scheduler.Default);

    public void Dispose()
    {
        _jobs.Dispose();
        _gate.Dispose();
    }

    public Task<JobResult> Create(Job job, IReadOnlyCollection<EntityId> basedOn) => Save(job, basedOn, isNew: true);

    public Task<JobResult> Update(Job job, IReadOnlyCollection<EntityId> basedOn) => Save(job, basedOn, isNew: false);

    public Task<JobResult> CompletePart(EntityId job, EntityId part)
        => ChangePart(
            job,
            part,
            (stored, storedPart) =>
            {
                if(storedPart.Completed is not null)
                {
                    return false;
                }

                DateTimeOffset now = timeProvider.GetUtcNow();
                storedPart.Completed = now;
                stored.Completed = stored.Parts.TrueForAll(other => other.Completed is not null) ? now.UtcTicks : null;
                return true;
            });

    public Task<JobResult> ReopenPart(EntityId job, EntityId part)
        => ChangePart(
            job,
            part,
            (stored, storedPart) =>
            {
                if(storedPart.Completed is null)
                {
                    return false;
                }

                storedPart.Completed = null;
                stored.Completed = null;
                return true;
            });

    private async Task<JobResult> ChangePart(EntityId job, EntityId part, Func<JobDb, JobPartDb, bool> change)
    {
        JobResult result = JobResult.NotFound;
        await Change(
            async db =>
            {
                JobDb? stored = await Find(db, job).ConfigureAwait(false);
                if(stored?.Parts.Find(candidate => string.Equals(candidate.Id, IdToString(part), StringComparison.Ordinal)) is not { } storedPart)
                {
                    return Effect.None;
                }

                bool wasCompleted = stored.Completed is not null;
                bool isChanged = change(stored, storedPart);
                result = JobResult.Done(stored.Completed is not null);
                if(!isChanged)
                {
                    return Effect.None;
                }

                stored.Version = IdToString(EntityId.CreateNew());
                return wasCompleted || stored.Completed is not null ? Effect.CompletedJobs : Effect.OpenJobs;
            }).ConfigureAwait(false);
        return result;
    }

    // The gate keeps the order of the published lists; the transaction also covers statements that run immediately.
    private async Task Change(Func<SpoolDataBase, Task<Effect>> change)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var effect = Effect.None;
            List<JobDb> open = [];
            DatabaseWorkitem workItem = new(
                async db =>
                {
                    IDbContextTransaction transaction = await db.Database.BeginTransactionAsync().ConfigureAwait(false);
                    await using (transaction.ConfigureAwait(false))
                    {
                        effect = await change(db).ConfigureAwait(false);
                        await db.SaveChangesAsync().ConfigureAwait(false);
                        open = effect == Effect.None ? [] : await ReadOpen(db).ConfigureAwait(false);
                        await transaction.CommitAsync().ConfigureAwait(false);
                    }
                },
                errorDispatcher.Send);
            await manager.RunItem(workItem).ConfigureAwait(false);
            Publish(effect, open);
        }
        finally
        {
            _gate.Release();
        }
    }

    private void Publish(Effect effect, IEnumerable<JobDb> open)
    {
        if(effect == Effect.None)
        {
            return;
        }

        if(effect == Effect.CompletedJobs)
        {
            _completedVersion = EntityId.CreateNew();
        }

        _jobs.OnNext(new JobList([.. open.Select(job => job.FromDatabase())], _completedVersion));
    }

    private Task Read(Func<SpoolDataBase, Task> read) => manager.RunItem(new DatabaseWorkitem(read, _ => { }));

    private static Task<List<JobDb>> ReadOpen(SpoolDataBase db)
        => db.Jobs.AsNoTracking().Include(job => job.Parts).Where(job => job.Completed == null).ToListAsync();

    private static Task<JobDb?> Find(SpoolDataBase db, EntityId id)
        => db.Jobs.Include(job => job.Parts).SingleOrDefaultAsync(job => job.Id == IdToString(id));

    // AddMonths cannot be translated, and only the times of the completed jobs are read.
    private static async Task<string[]> FindCompleted(SpoolDataBase db, Func<DateTimeOffset, bool> isExpired)
    {
        var jobs = await db.Jobs.Where(job => job.Completed != null)
                           .Select(job => new { job.Id, Completed = job.Completed!.Value })
                           .ToListAsync()
                           .ConfigureAwait(false);
        return [.. jobs.Where(job => isExpired(new DateTimeOffset(job.Completed, TimeSpan.Zero))).Select(job => job.Id)];
    }

    private static string IdToString(EntityId id) => id.Value.ToString("D", CultureInfo.InvariantCulture);

    private async Task<JobResult> Save(Job job, IReadOnlyCollection<EntityId> basedOn, bool isNew)
    {
        JobResult result = JobResult.NotFound;
        await Change(
            async db =>
            {
                JobDb? stored = await Find(db, job.Id).ConfigureAwait(false);
                if(stored is null && !isNew)
                {
                    return Effect.None;
                }

                if(stored is not null && FindObstacle(stored, job, basedOn) is { } obstacle)
                {
                    result = obstacle;
                    return Effect.None;
                }

                Job merged = TakeCompletion(job, stored);
                Store(db, stored, merged.ToDatabase());
                result = JobResult.Done(!merged.IsOpen);
                return merged.IsOpen ? Effect.OpenJobs : Effect.CompletedJobs;
            }).ConfigureAwait(false);
        return result;
    }

    // Null if the job may be saved.
    private static JobResult? FindObstacle(JobDb stored, Job job, IReadOnlyCollection<EntityId> basedOn)
    {
        // This request has already been carried out, only its answer was lost.
        if(string.Equals(stored.Version, IdToString(job.Version), StringComparison.Ordinal))
        {
            return JobResult.Done(stored.Completed is not null);
        }

        if(stored.Completed is not null)
        {
            return JobResult.AlreadyCompleted;
        }

        if(!basedOn.Contains(EntityId.From(Guid.Parse(stored.Version))))
        {
            return JobResult.Changed;
        }

        Dictionary<EntityId, JobPart> parts = job.Parts.ToDictionary(part => part.Id);
        bool isUnchanged = stored.FromDatabase().Parts
                                 .Where(part => !part.IsOpen)
                                 .All(part => parts.TryGetValue(part.Id, out JobPart? input) && input with { Completed = part.Completed } == part);
        return isUnchanged ? null : JobResult.Invalid("Erledigte Teile lassen sich erst ändern, wenn ihr Abschluss zurückgenommen ist.");
    }

    // The times come from the database and never from the browser.
    private Job TakeCompletion(Job job, JobDb? stored)
    {
        Dictionary<string, DateTimeOffset?> completions = (stored?.Parts ?? []).ToDictionary(part => part.Id, part => part.Completed, StringComparer.Ordinal);
        ImmutableList<JobPart> parts = job.Parts.ConvertAll(part => part with { Completed = completions.GetValueOrDefault(IdToString(part.Id)) });
        return job with { Parts = parts, Completed = parts.TrueForAll(part => !part.IsOpen) ? timeProvider.GetUtcNow() : null };
    }

    private static void Store(SpoolDataBase db, JobDb? stored, JobDb changed)
    {
        if(stored is null)
        {
            db.Jobs.Add(changed);
            return;
        }

        db.Entry(stored).CurrentValues.SetValues(changed);
        Dictionary<string, JobPartDb> storedParts = stored.Parts.ToDictionary(part => part.Id, StringComparer.Ordinal);
        foreach (JobPartDb part in changed.Parts)
        {
            if(storedParts.Remove(part.Id, out JobPartDb? storedPart))
            {
                db.Entry(storedPart).CurrentValues.SetValues(part);
            }
            else
            {
                db.JobParts.Add(part);
            }
        }

        db.JobParts.RemoveRange(storedParts.Values);
    }

    internal Task Init() => Change(_ => Task.FromResult(Effect.OpenJobs));

    /// <summary>
    ///     Runs a change of a foil together with the one of the jobs: the parts follow the new name, and the open jobs get a
    ///     new version, so that no form overwrites it.
    /// </summary>
    internal Task Rename(EntityId oldId, SpoolData renamed, Func<SpoolDataBase, Task> renameFoil)
        => Change(
            async db =>
            {
                await renameFoil(db).ConfigureAwait(false);

                string id = IdToString(oldId);
                string newId = IdToString(renamed.Id);
                string name = renamed.Name.Value;
                string category = renamed.Category.Value;
                string version = IdToString(EntityId.CreateNew());

                // The jobs first, because afterwards the old name no longer leads to them.
                await db.Jobs.Where(job => job.Completed == null && job.Parts.Any(part => part.SpoolId == id))
                        .ExecuteUpdateAsync(update => update.SetProperty(job => job.Version, version))
                        .ConfigureAwait(false);
                await db.JobParts.Where(part => part.SpoolId == id)
                        .ExecuteUpdateAsync(update => update.SetProperty(part => part.SpoolId, newId)
                                                            .SetProperty(part => part.Name, name)
                                                            .SetProperty(part => part.Category, category))
                        .ConfigureAwait(false);
                return Effect.CompletedJobs;
            });

    public async Task<bool> Delete(EntityId job)
    {
        var isFound = false;
        await Change(
            async db =>
            {
                if(await Find(db, job).ConfigureAwait(false) is not { } stored)
                {
                    return Effect.None;
                }

                isFound = true;
                db.Jobs.Remove(stored);
                return stored.Completed is null ? Effect.OpenJobs : Effect.CompletedJobs;
            }).ConfigureAwait(false);
        return isFound;
    }

    /// <summary>Deletes all completed jobs whose time of completion matches, and returns the number.</summary>
    public async Task<int> RemoveCompleted(Func<DateTimeOffset, bool> isExpired)
    {
        var count = 0;
        await Change(
            async db =>
            {
                string[] ids = await FindCompleted(db, isExpired).ConfigureAwait(false);
                if(ids.Length == 0)
                {
                    return Effect.None;
                }

                // The database deletes the parts together with their job.
                count = await db.Jobs.Where(job => ids.Contains(job.Id)).ExecuteDeleteAsync().ConfigureAwait(false);
                return Effect.CompletedJobs;
            }).ConfigureAwait(false);
        return count;
    }

    public async Task<int> CountCompleted(Func<DateTimeOffset, bool> isExpired)
    {
        var count = 0;
        await Read(async db => count = (await FindCompleted(db, isExpired).ConfigureAwait(false)).Length).ConfigureAwait(false);
        return count;
    }

    /// <summary>Reads the completed jobs from the database, because their number has no limit.</summary>
    public async Task<CompletedJobs> GetCompleted(int count)
    {
        List<JobDb> rows = [];
        await Read(async db => rows = await db.Jobs.AsNoTracking()
                                              .Include(job => job.Parts)
                                              .Where(job => job.Completed != null)
                                              .OrderByDescending(job => job.Completed)
                                              .ThenByDescending(job => job.Id)
                                              .Take(count + 1)
                                              .ToListAsync()
                                              .ConfigureAwait(false)).ConfigureAwait(false);
        return new CompletedJobs([.. rows.Take(count).Select(job => job.FromDatabase())], rows.Count > count);
    }
}
