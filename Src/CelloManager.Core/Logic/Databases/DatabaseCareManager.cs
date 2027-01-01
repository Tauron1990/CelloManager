using System.Collections.Immutable;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using CelloManager.Core.Data;
using CelloManager.Core.Logic.Updates;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Databases;

/// <param name="databases">All databases of the server.</param>
/// <param name="backgroundWork">Keeps the compaction apart from other background work.</param>
/// <param name="space">Measures the file system of a folder.</param>
/// <param name="logger">Logger.</param>
public sealed class DatabaseCareManager(
    IEnumerable<ServerDatabase> databases,
    BackgroundWork backgroundWork,
    Func<string, FolderSpace> space,
    ILogger<DatabaseCareManager> logger) : IDatabaseCareManager
{
    private const string Title = "Datenbankpflege";

    // The copy that SQLite writes and the write-ahead log.
    private const int SpaceFactor = 2;

    // Nightly compaction starts when more than a quarter is empty.
    private const int FreeDivisor = 4;
    private const int SqliteFull = 13;

    private readonly ImmutableArray<ServerDatabase> _databases = [.. databases];
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _measureGate = new(1, 1);
    private readonly BehaviorSubject<DatabaseCareStatus> _status = new(new DatabaseCareStatus());

    // Delivered on other threads, so that a slow browser never blocks the care.
    public IObservable<DatabaseCareStatus> Status => _status.DistinctUntilChanged().ObserveOn(Scheduler.Default);

    public async Task Measure()
    {
        // The new values follow at the end of the compaction anyway.
        if(_status.Value.IsCompacting) return;

        await MeasureAll(status => status).ConfigureAwait(false);
    }

    public Task<ErrorMessage?> Compact(EntityId runId)
    {
        if(!backgroundWork.TryBeginAlone(BackgroundWorkKind.DatabaseCare, out IDisposable? work, out BackgroundWorkKind obstacle))
        {
            return Task.FromResult<ErrorMessage?>(new ErrorMessage(Title, Describe(obstacle)));
        }

        Change(status => status with { IsCompacting = true });
        _ = Task.Run(() => CompactAll(runId, work));
        return Task.FromResult<ErrorMessage?>(null);
    }

    /// <summary>Updates the statistics of all databases and compacts those with much empty space. Problems are only logged.</summary>
    public async Task RunNightly()
    {
        bool isAlone = backgroundWork.TryBeginAlone(BackgroundWorkKind.DatabaseCare, out IDisposable? work, out BackgroundWorkKind obstacle);
        foreach (ServerDatabase database in _databases)
        {
            await Optimize(database).ConfigureAwait(false);
        }

        if(!isAlone)
        {
            logger.LogInformation(new EventId(14003, "CompactionPostponed"), "The databases are not compacted tonight because of other background work ({Obstacle})", obstacle);
            return;
        }

        foreach (ServerDatabase database in _databases)
        {
            await CompactIfUseful(database).ConfigureAwait(false);
        }

        await MeasureAll(status => End(status, work!)).ConfigureAwait(false);
    }

    // Called inside the lock of Change: a compaction that starts now can only report its start afterwards.
    private static DatabaseCareStatus End(DatabaseCareStatus status, IDisposable work)
    {
        work.Dispose();
        return status with { IsCompacting = false };
    }

    private static string Describe(BackgroundWorkKind obstacle)
        => obstacle switch
        {
            BackgroundWorkKind.ExpiredData => "Gerade werden abgelaufene Daten gelöscht. Bitte später noch einmal versuchen.",
            BackgroundWorkKind.Update => "Gerade wird ein Update eingespielt. Bitte später noch einmal versuchen.",
            BackgroundWorkKind.Restart => "CelloManager startet gerade neu. Bitte danach noch einmal versuchen.",
            _ => "Die Datenbankpflege läuft bereits.",
        };

    private async Task CompactAll(EntityId runId, IDisposable work)
    {
        long gain = 0;
        ImmutableList<CompactionFailure> failures = [];
        foreach (ServerDatabase database in _databases)
        {
            try
            {
                if(await FindShortage(database).ConfigureAwait(false) is { } shortage)
                {
                    failures = failures.Add(new CompactionFailure(database.Name, shortage));
                    continue;
                }

                gain += await Compact(database).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                failures = failures.Add(new CompactionFailure(database.Name, ReportFailure(database, exception)));
            }
        }

        await MeasureAll(status => End(status, work) with { LastCompaction = new CompactionResult(runId, gain, failures) }).ConfigureAwait(false);
    }

    private async Task CompactIfUseful(ServerDatabase database)
    {
        try
        {
            DatabaseUsage usage = await database.Measure().ConfigureAwait(false);
            if(usage.Free * FreeDivisor <= usage.Size) return;

            if(await FindShortage(database).ConfigureAwait(false) is { } shortage)
            {
                logger.LogWarning(new EventId(14002, "CompactionWithoutSpace"), "{Database} was not compacted. {Reason}", database.Name, shortage);
                return;
            }

            Change(status => status with { IsCompacting = true });
            await Compact(database).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            ReportFailure(database, exception);
        }
    }

    private async Task<long> Compact(ServerDatabase database)
    {
        long gain = await database.Compact().ConfigureAwait(false);
        logger.LogInformation(new EventId(14000, "DatabaseCompacted"), "{Database} was compacted and is {Gain} bytes smaller", database.Name, gain);
        return gain;
    }

    private async Task Optimize(ServerDatabase database)
    {
        try
        {
            await database.Optimize().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            logger.LogError(new EventId(14004, "OptimizationFailed"), exception, "The statistics of {Database} could not be updated", database.Name);
        }
    }

    private async Task<string?> FindShortage(ServerDatabase database)
    {
        long required = (await database.Measure().ConfigureAwait(false)).Size * SpaceFactor;
        long available = MeasureSpace(database.Directory);
        return available >= required
            ? null
            : $"Benötigt werden {DataSize.Format(required)} freier Speicherplatz, frei sind {DataSize.Format(available)}.";
    }

    private long MeasureSpace(string directory)
    {
        try
        {
            return space(directory).Available;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // SQLite reports a shortage by itself and leaves the database unchanged.
            logger.LogInformation(new EventId(14006, "FreeSpaceUnknown"), exception, "The free space for the databases could not be determined");
            return long.MaxValue;
        }
    }

    private string ReportFailure(ServerDatabase database, Exception exception)
    {
        logger.LogError(new EventId(14001, "CompactionFailed"), exception, "{Database} could not be compacted", database.Name);
        return exception is SqliteException { SqliteErrorCode: SqliteFull }
            ? "Der Speicherplatz auf dem Laufwerk der Datenbank oder im Ordner für temporäre Dateien reicht nicht aus."
            : "Es ist ein unerwarteter Fehler aufgetreten. Einzelheiten stehen in den Meldungen.";
    }

    // One after the other, so that an older measurement never replaces a newer one.
    private async Task MeasureAll(Func<DatabaseCareStatus, DatabaseCareStatus> change)
    {
        await _measureGate.WaitAsync().ConfigureAwait(false);
        try
        {
            DatabaseUsage? usage = await ReadUsage().ConfigureAwait(false);
            Change(status => change(status) with { Usage = usage, IsUnreadable = usage is null });
        }
        finally
        {
            _measureGate.Release();
        }
    }

    private async Task<DatabaseUsage?> ReadUsage()
    {
        try
        {
            DatabaseUsage total = new(0, 0);
            foreach (ServerDatabase database in _databases)
            {
                DatabaseUsage usage = await database.Measure().ConfigureAwait(false);
                total = new DatabaseUsage(total.Size + usage.Size, total.Free + usage.Free);
            }

            return total;
        }
        catch (Exception exception)
        {
            logger.LogWarning(new EventId(14005, "DatabasesUnreadable"), exception, "The size of the databases could not be determined");
            return null;
        }
    }

    private void Change(Func<DatabaseCareStatus, DatabaseCareStatus> change)
    {
        lock (_lock)
        {
            _status.OnNext(change(_status.Value));
        }
    }
}
