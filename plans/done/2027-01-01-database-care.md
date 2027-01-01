# Care of the databases

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because the locking, the compaction, the removal of the yearly task and the logic of the view model, which would otherwise need Opus, are given as code that was compiled and run against all acceptance tests; the rest follows patterns in the repository.
- **Goal:** Every night the server updates the statistics of its databases and compacts a file when more than a quarter of it is empty. The options show the size and the empty space, and a button compacts at once. The yearly run disappears, also from existing installations.
- **Specification:** [docs/features/database-care.md](../../docs/features/database-care.md) R1 to R16 and all failure and boundary cases; `R14 (approved)` in [docs/features/server-operation.md](../../docs/features/server-operation.md)

## Acceptance criteria

`Contract`, `Compaction`, `Nightly`, `Update`, `Server`, `Removal`, `Api`, `Events` and `Panel` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R1 | Every `*.db` file in the folder of the databases is registered as `ServerDatabase` | Server `EveryDatabaseFile...` |
| R2 | A broken database or a shortage of space for one file does not stop the others | Compaction `BrokenDatabase...`, `TwiceTheSize...`; Nightly `BrokenDatabase...`, `MissingSpaceIs...` |
| R3 | Daily at 3 o'clock in the time zone of the server, after the deletion of expired data, statistics for all databases; a missed run is caught up once | Server `TaskRunsAtThree...`, `MissedRun...`; Nightly `StatisticsOf...` |
| R4 | More than a quarter empty: compacted. Exactly a quarter: unchanged | Nightly `ExactlyAQuarter...` |
| R5 | The care also runs after a failed deletion | Server `FailedDeletion...` |
| R6 | Exactly twice the size is enough, one byte less is not; also for the button | Compaction `TwiceTheSize...`; Nightly `MissingSpaceIs...` |
| R7 | Deleting expired data, an update and a running care prevent the compaction; the button names the reason, the night only skips the compaction | Compaction `OtherBackgroundWork...`, `OnlyOneOfTwo...`; Nightly `OtherBackgroundWork...`; Update; Api `Rejection...` |
| R8 | Changes during the compaction wait, are kept and report no error | Server `ChangesDuring...` |
| R9 | The file on the disk is smaller while the server is running | Compaction `FilesOnTheDisk...`; Server `MissedRun...` |
| R10 | Own frame below the information about the program; no permission needed | Panel `FrameStands...`; UI check 1 |
| R11 | Size, empty space and percentage, marked as approximate | Panel `FrameStands...`; Contract `SizeIsShort...`; Compaction `MeasurementAdds...` |
| R12 | The button compacts everything; without empty space a hint, and the button stays enabled | Compaction `FilesOnTheDisk...`; Panel `WithoutEmptySpace...` |
| R13 | Only the browser of the click names the gain, or the database and the reason | Panel `ClickStarts...`, `WithoutAGain...`, `UnchangedDatabases...`, `OtherBrowsers...`; Compaction `WithoutEmptySpace...` |
| R14 | Measured at every opening of the options and after every care | Panel `EveryOpening...`; Compaction `FilesOnTheDisk...`; Nightly `StatisticsOf...` |
| R15 | The stored yearly task, also with an interrupted run, is removed without a run and without a warning | Removal, all tests |
| R16 | Every compaction is logged with database and gain; failures are errors, a shortage at night is a warning | Compaction `FilesOnTheDisk...`, `BrokenDatabase...`; Nightly `MissingSpace...`, `BrokenDatabase...` |
| Two browsers click almost at once | One compaction; the others are told that it is running | Compaction `OnlyOneOfTwo...`; Panel `RejectionIsShown...` |
| Too little space after the click | Nothing changes; required and free space are named | Compaction `TwiceTheSize...` |
| Free space unknown | Counts as sufficient | Compaction `UnknownFreeSpace...` |
| Server ends during the compaction | The data stay complete | Checked by the planner, see "Decisions, facts and assumptions" |
| Connection lost after the click | The server finishes; the new values arrive after the reconnect | Panel `LostResponse...`, `ResultOfARunning...`; Events; Api `ValuesAndResult...` |
| Files cannot be measured | The frame says so, no values, button locked | Compaction `UnreadableDatabase...`; Panel `WithoutValues...`, `UnreachableServer...` |

## Scope

Paths are relative to `Src`. `Services` is `ColloManager.Services`, `Core` is `CelloManager.Core`, `UI` is `CelloManager.UI`, `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** `Services/Logic/Databases/DataSize.cs`; `Core/BackgroundWork.cs`, `Core/Data/ServerDatabase.cs`, `Core/Logic/Databases/DatabaseCareManager.cs`; the property `DatabaseCare` in `Client/Core/EventApi.cs`; the parameter `backgroundWork` in `Core/Logic/Updates/UpdateManager.cs`. Remove the `#pragma warning disable CS9113` pairs that belong to them.
- **Modify:** `Services/SerializerContext.cs`; `Core/Data/DataModule.cs`, `Core/Logic/LogicModule.cs`; in `Core/Tasks/` `TasksInit.cs`, `CleanUpExpiredDataTask.cs`, `CleanUpExpiredDataTaskHandler.cs`; `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`; in `Client/Core/` `ClientCoreConfig.cs`, `IEventApi.cs`, `IEventApiConnection.cs`; `UI/CelloManagerUI.cs`, `UI/_Imports.razor`, `UI/Pages/Options.razor`; the documents of step 7
- **Create:** `Core/Tasks/YearlyTaskRemoval.cs`; `Host/Services/DatabaseCareManagerApi.cs`; in `Client/Core/` `IDatabaseCareManagerApi.cs`, `DatabaseCareManagerApi.cs`; `UI/ViewModels/Databases/DatabaseCareViewModel.cs`, `UI/Components/Databases/DatabaseCarePanel.razor`
- **Delete:** `Core/Tasks/CleanUpDatabaseTask.cs`, `Core/Tasks/CleanUpDatabaseTaskhandler.cs`
- **Already complete in the commit of the tests:** the other types in `Services/Logic/Databases`, `SsEventNames.DatabaseCare`, `Core/BackgroundWorkKind.cs`, the registration of `BackgroundWork` in `DataModule` and its use in `UpdateModule`.
- **Unchanged:** packages, migrations, `DataOperationManager`, the task key and type name of the daily task, the backups of the update, `App.db`, the specifications.
- **Out of scope:** everything under "Abgrenzung" in the specification.

## Decisions, facts and assumptions

Facts marked with *verified* were observed by the planner with EverTask 4.0.0, SQLite 3.53.4 and disposable databases.

- **The nightly run is the existing daily task.** Its handler deletes expired data and then calls `DatabaseCareManager.RunNightly()`. Order (R3) and independence of a failure (R5) follow from that, and no second schedule is needed.
- **3 o'clock in the time zone of the server.** EverTask plans in UTC without a time zone, so the task has run at 4 or 5 o'clock in Germany until now. *Verified:* dispatching it again with the same key changes the stored schedule, also of existing installations; the run that is already planned keeps its time, the following ones are at 3:00. If the last run before the update was missed, EverTask can once catch it up twice or plan one more run in UTC, because its recovery and the dispatch overlap at the start. Both are harmless; the planner accepted this.
- **The yearly task must be removed before EverTask starts.** *Verified:* without its class EverTask would log a warning and mark the stored task as failed. `IHostedLifecycleService.StartingAsync` comes before the start of every hosted service, so EverTask never sees the rows. *Verified:* `ITaskStorage.Remove` of a schedule also deletes its planned runs, and removing those afterwards logs a warning; therefore runs first, then the schedule.
- **`spools.db` is compacted as one item of the queue** in `DataOperationManager`. All other operations wait behind it without noticing (R8). EverTask uses `tasks.db` at any time through its own connections; there SQLite itself lets the others wait. *Verified* with bookings during the compaction and with the running scheduler.
- **`VACUUM` only writes to the write-ahead log.** *Verified:* the file shrinks with `PRAGMA wal_checkpoint(TRUNCATE)`, also while pooled connections are open. The size is page count times page size, because the main file alone can be much smaller than the database before a checkpoint.
- **`PRAGMA optimize = 0x10002`**, not the plain form: the plain form only looks at tables that the same connection has used, so it would do nothing on a fresh connection. *Verified:* the statistics exist afterwards.
- **A crash is harmless.** *Verified:* a process killed at four moments of `VACUUM` left a database that passes `integrity_check` with all rows.
- **`BackgroundWork`** knows the running work. Deleting expired data and updates always register and never wait; only the compaction asks for being alone (R7). If one of the others starts during a compaction, it runs as well: its database operations wait in the queue.
- **The button only starts the compaction.** The HTTP client gives up after ten seconds, so the result arrives through the events. The browser creates the id of the run; it recognizes its result even if the response was lost.
- **1 MB is 1 000 000 bytes**, as in the messages of the updater.
- **A shortage of space** after a click is only shown to the user; at night it is a warning in the log.
- **Assumptions:** SQLite writes the temporary copy for `VACUUM` into the folder for temporary files, which can be on another drive. Only the drive of the database is checked, as specified; a shortage there makes `VACUUM` fail with `SQLITE_FULL` (13), leaves the database unchanged and is reported. This was not provoked. EverTask can log that a missed run was planned twice at the start and ignored once; the unchanged version does so as well.
- The main session changed `End` in `DatabaseCareManager` after the trial implementation: the end of the work and the status are now one step. Only the acceptance tests of step 3 have to confirm this part.
- Added in the review: after a restart of the server the open options ask it to measure again, because a new process has no values yet (`RestartedServerIsAskedToMeasureAgain`). The code of `DatabaseCareViewModel` in step 6 is older than that.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases.
- CelloManager may be running and lock the `bin` folder of the host. Never stop it; stop and report instead.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, `ConfigureAwait(true)` in view models.
- `GET` endpoints never change state.
- MVVM: derived values in the view model, commands through `CommandHelper`.
- Flare parameters: use only those that occur in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German and exactly as given here, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled.
- Code under "Critical code" is tested as it stands. Copy it unchanged, including its comments.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/database-care`; **base branch:** `develop`
- **Commit:** `e84169e1a0524b225f1be105a2debd63ac210f28`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/DatabaseCareContractTests.cs` (Contract)
  - `Src/CelloManager.Core.Tests/Databases/`: `DatabaseCompactionTests.cs` (Compaction), `NightlyDatabaseCareTests.cs` (Nightly), `DatabaseCareFixture.cs`
  - `Src/CelloManager.Core.Tests/Updates/UpdateManagerTests.cs`, `InstallationIsBackgroundWorkUntilItFails` (Update)
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `NightlyDatabaseCareTests.cs` (Server), `YearlyTaskRemovalTests.cs` (Removal), `DatabaseCareApiTests.cs` (Api), `EventReconnectTests.cs` (Events), `DatabaseCareServer.cs`
  - `Src/CelloManager.UI.Tests/`: `DatabaseCarePanelTests.cs` (Panel), `FakeDatabaseCareManager.cs`, `EditorTestContext.cs`
- **Command:** `dotnet test --project <project>`. Run the projects one after the other.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 259 passed | 267, 8 failed | `NotImplementedException`; type not registered | 267 passed |
| `Src/CelloManager.Core.Tests` | 623, none failed | 646, 23 failed | `NotImplementedException` | 646, none failed |
| `Src/CelloManager.UI.Tests` | 520 passed | 532, 12 failed | the frame is missing | 532 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 377 passed | 390, 15 failed | services not registered; 404 instead of the expected status; yearly task still stored; event missing | 390 passed |

- In `CelloManager.Core.Tests` 6 or 7 tests are skipped: 6 need Linux, and `LinuxStartScriptTests` skips one more if WSL has `libicu`.
- Two tests that existed before now fail on purpose, because they expect one more stream: `EventReconnectTests.Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce`.
- The planner made all tests pass with a trial implementation in a temporary worktree, which has been removed; the suites of Core and the host passed three times in a row. The numbers after each step come from replaying the steps in this order.

## Preflight

1. `git branch --show-current` prints `task/database-care`.
2. `git status --short` prints nothing.
3. `git diff e84169e1a0524b225f1be105a2debd63ac210f28 -- Src` prints nothing.
4. `dotnet build CelloManager.slnx` succeeds, and the four test commands give the numbers in column "Now".

## Steps

### [x] Step 1: Complete the contract

- **Files:** `Services/Logic/Databases/DataSize.cs`, `Services/SerializerContext.cs` (modify)
- **Change:** in `SerializerContext` register `[JsonSerializable(typeof(DatabaseCareStatus))]` beside the other attributes, with `using ColloManager.Services.Logic.Databases;`. Replace the content of `DataSize.cs`.
- **Critical code**, `DataSize.cs`:
  ```csharp
  using System.Globalization;

  namespace ColloManager.Services.Logic.Databases;

  public static class DataSize
  {
      private const double Kilobyte = 1_000;
      private const double Megabyte = 1_000_000;

      // Smaller values would be shown as 0,0 MB.
      private const long SmallestMegabytes = 50_000;

      /// <summary>Describes a number of bytes for the user, for example 4,2 MB or 20 kB.</summary>
      public static string Format(long bytes)
          => bytes < SmallestMegabytes
              ? $"{(bytes / Kilobyte).ToString("F0", CultureInfo.CurrentCulture)} kB"
              : $"{(bytes / Megabyte).ToString("F1", CultureInfo.CurrentCulture)} MB";
  }
  ```
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests`
- **Expected:** 267 passed.

### [x] Step 2: Know the running background work

- **Files:** `Core/BackgroundWork.cs`, `Core/Logic/Updates/UpdateManager.cs` (modify)
- **Change:** in `UpdateManager` remove the `#pragma` pair around the parameter `backgroundWork`. Then, in `Install`, `Run` and the `catch` of `Run`, the three changes below. Replace the content of `BackgroundWork.cs`.
- **Critical code**, `UpdateManager.cs`:
  ```csharp
  // in Install, instead of: _ = Task.Run(() => Run(release));
  IDisposable work = backgroundWork.Begin(BackgroundWorkKind.Update);
  _ = Task.Run(() => Run(release, work));

  // the signature of Run
  // The work only ends after a failure; otherwise it lasts until the restart.
  private async Task Run(ReleaseInfo release, IDisposable work)

  // in Run, as the first statement of the catch block
  work.Dispose();
  ```
  `BackgroundWork.cs`:
  ```csharp
  using System.Diagnostics.CodeAnalysis;

  namespace CelloManager.Core;

  /// <summary>Knows the running background work, because databases are only compacted while there is no other.</summary>
  public sealed class BackgroundWork
  {
      private readonly Lock _lock = new();
      private readonly List<Lease> _running = [];

      /// <summary>Registers work that never waits for other work. It ends when the result is disposed.</summary>
      public IDisposable Begin(BackgroundWorkKind kind)
      {
          lock (_lock)
          {
              return Add(kind);
          }
      }

      /// <summary>Registers work only if no other is running; otherwise returns false and the kind of the other work.</summary>
      public bool TryBeginAlone(BackgroundWorkKind kind, [NotNullWhen(true)] out IDisposable? work, out BackgroundWorkKind obstacle)
      {
          lock (_lock)
          {
              if(_running.Count > 0)
              {
                  work = null;
                  obstacle = _running[0].Kind;
                  return false;
              }

              work = Add(kind);
              obstacle = default;
              return true;
          }
      }

      private Lease Add(BackgroundWorkKind kind)
      {
          Lease lease = new(this, kind);
          _running.Add(lease);
          return lease;
      }

      private void End(Lease lease)
      {
          lock (_lock)
          {
              _running.Remove(lease);
          }
      }

      private sealed class Lease(BackgroundWork owner, BackgroundWorkKind kind) : IDisposable
      {
          public BackgroundWorkKind Kind => kind;

          public void Dispose() => owner.End(this);
      }
  }
  ```
- **Do not:** use `using` for the work in `UpdateManager`; after a successful installation it must last until the process ends.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 22 tests fail, all in `CelloManager.Core.Tests.Databases`.

### [x] Step 3: Measure, optimize and compact

- **Files:** `Core/Data/ServerDatabase.cs`, `Core/Logic/Databases/DatabaseCareManager.cs` (modify)
- **Change:** replace the content of both files. `EventId` block 14000 belongs to the care of the databases.
- **Critical code**, `ServerDatabase.cs`:
  ```csharp
  using System.Globalization;
  using ColloManager.Services.Logic.Databases;
  using Microsoft.Data.Sqlite;

  namespace CelloManager.Core.Data;

  /// <summary>A database file of the server and the care that it needs. Register every database here, so that it is included.</summary>
  /// <param name="path">Path of the file.</param>
  /// <param name="access">Runs an action when nothing else of the server uses the database.</param>
  public sealed class ServerDatabase(string path, Func<Func<Task>, Task> access)
  {
      // Long enough for EverTask, which writes to its database at any time.
      private const int CheckpointLimit = 10_000;

      public string Name { get; } = Path.GetFileName(path);

      public string Directory { get; } = Path.GetDirectoryName(Path.GetFullPath(path))!;

      public async Task<DatabaseUsage> Measure()
      {
          DatabaseUsage? usage = null;
          await Run(async connection => usage = await ReadUsage(connection).ConfigureAwait(false)).ConfigureAwait(false);
          return usage!;
      }

      /// <summary>Updates the statistics with which SQLite plans queries, for every table that needs it.</summary>
      public Task Optimize()
          // Without 0x10000 SQLite only checks tables that this connection has used, so it would do nothing.
          => Run(connection => Execute(connection, "PRAGMA optimize = 0x10002"));

      /// <summary>Writes the file again without empty space and returns by how many bytes it became smaller.</summary>
      public async Task<long> Compact()
      {
          long gain = 0;
          await Run(async connection =>
                    {
                        DatabaseUsage before = await ReadUsage(connection).ConfigureAwait(false);
                        await Execute(connection, "VACUUM").ConfigureAwait(false);
                        await ShrinkFile(connection).ConfigureAwait(false);
                        DatabaseUsage after = await ReadUsage(connection).ConfigureAwait(false);
                        gain = Math.Max(before.Size - after.Size, 0);
                    }).ConfigureAwait(false);
          return gain;
      }

      // VACUUM only writes to the write-ahead log; the file itself shrinks with a complete checkpoint.
      private static async Task ShrinkFile(SqliteConnection connection)
      {
          await Execute(connection, $"PRAGMA busy_timeout = {CheckpointLimit.ToString(CultureInfo.InvariantCulture)}").ConfigureAwait(false);
          if(await ReadNumber(connection, "PRAGMA wal_checkpoint(TRUNCATE)").ConfigureAwait(false) != 0)
          {
              throw new IOException("The database is compacted, but its file is in use and could not be shortened yet.");
          }
      }

      private static async Task<DatabaseUsage> ReadUsage(SqliteConnection connection)
      {
          long pageSize = await ReadNumber(connection, "PRAGMA page_size").ConfigureAwait(false);
          long pages = await ReadNumber(connection, "PRAGMA page_count").ConfigureAwait(false);
          long free = await ReadNumber(connection, "PRAGMA freelist_count").ConfigureAwait(false);
          return new DatabaseUsage(pages * pageSize, free * pageSize);
      }

      private static async Task Execute(SqliteConnection connection, string sql)
      {
          SqliteCommand command = connection.CreateCommand();
          await using (command.ConfigureAwait(false))
          {
              command.CommandText = sql;
              await command.ExecuteNonQueryAsync().ConfigureAwait(false);
          }
      }

      private static async Task<long> ReadNumber(SqliteConnection connection, string sql)
      {
          SqliteCommand command = connection.CreateCommand();
          await using (command.ConfigureAwait(false))
          {
              command.CommandText = sql;
              return Convert.ToInt64(await command.ExecuteScalarAsync().ConfigureAwait(false), CultureInfo.InvariantCulture);
          }
      }

      // A connection of its own, because VACUUM must not run in a transaction. ReadWrite never creates a missing file.
      private Task Run(Func<SqliteConnection, Task> action)
          => access(async () =>
                    {
                        SqliteConnection connection = new(
                            new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ConnectionString);
                        await using (connection.ConfigureAwait(false))
                        {
                            await connection.OpenAsync().ConfigureAwait(false);
                            await action(connection).ConfigureAwait(false);
                        }
                    });
  }
  ```
  `DatabaseCareManager.cs`:
  ```csharp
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
  ```
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** no failed test.

### [x] Step 4: Run it every night and remove the yearly task

- **Files:** `Core/Tasks/YearlyTaskRemoval.cs` (create); `Core/Data/DataModule.cs`, `Core/Logic/LogicModule.cs`, `Core/Tasks/TasksInit.cs`, `Core/Tasks/CleanUpExpiredDataTask.cs`, `Core/Tasks/CleanUpExpiredDataTaskHandler.cs` (modify); `Core/Tasks/CleanUpDatabaseTask.cs`, `Core/Tasks/CleanUpDatabaseTaskhandler.cs` (delete)
- **Change:**
  - `TasksInit`: delete the first `dispatcher.Dispatch(...)` statement with the key `Clean-Up-SpoolDatabase`. In the remaining one insert `.InTimeZone(GetTimeZone())` between `.Schedule()` and `.EveryDay()`. Add `GetTimeZone`.
  - `CleanUpExpiredDataTask`: the summary becomes `Deletes daily whatever has expired and then takes care of the databases. The type name is part of the stored task.`
  - `DataModule.Config`: insert the registrations directly after `services.AddSingleton<BackgroundWork>();`, and the method `RunAsWorkItem` before `CreateConfiguration`. Additional namespaces: `System.Runtime.ExceptionServices`, `CelloManager.Core.Tasks`.
  - `LogicModule.Config`: insert the registrations directly after `.AddHostedService<RepositoryStartUp>()`. Additional namespaces: `CelloManager.Core.Data`, `CelloManager.Core.Logic.Databases`, `CelloManager.Core.Logic.Updates`, `ColloManager.Services.Logic.Databases`, `Microsoft.Extensions.Logging`.
  - Create `YearlyTaskRemoval.cs` and replace the content of `CleanUpExpiredDataTaskHandler.cs`.
- **Critical code**, `TasksInit.cs`:
  ```csharp
  // EverTask stores the id. Linux can have a local time zone without a known one, which could not be loaded again.
  private static TimeZoneInfo GetTimeZone()
      => TimeZoneInfo.TryFindSystemTimeZoneById(TimeZoneInfo.Local.Id, out TimeZoneInfo? local) ? local : TimeZoneInfo.Utc;
  ```
  `DataModule.cs`, registrations and method:
  ```csharp
  services.AddSingleton(provider => new ServerDatabase(
                            spoolDatabasePath,
                            action => RunAsWorkItem(provider.GetRequiredService<DataOperationManager>(), action)));
  services.AddSingleton(new ServerDatabase(taskDatabasePath, action => action()));
  services.AddHostedService<YearlyTaskRemoval>();
  ```

  ```csharp
  /// <summary>Lets all other operations wait, which would otherwise find the database locked.</summary>
  private static async Task RunAsWorkItem(DataOperationManager manager, Func<Task> action)
  {
      // Kept from the worker, which would log it a second time.
      ExceptionDispatchInfo? error = null;
      DatabaseWorkitem workItem = new(
          async _ =>
          {
              try
              {
                  await action().ConfigureAwait(false);
              }
              catch (Exception exception)
              {
                  error = ExceptionDispatchInfo.Capture(exception);
              }
          },
          _ => { });
      await manager.RunItem(workItem).ConfigureAwait(false);
      error?.Throw();
  }
  ```
  `LogicModule.cs`:
  ```csharp
  .AddSingleton(provider => new DatabaseCareManager(
                        provider.GetServices<ServerDatabase>(),
                        provider.GetRequiredService<BackgroundWork>(),
                        FolderSpace.Measure,
                        provider.GetRequiredService<ILogger<DatabaseCareManager>>()))
  .AddSingleton<IDatabaseCareManager>(provider => provider.GetRequiredService<DatabaseCareManager>())
  ```
  `CleanUpExpiredDataTaskHandler.cs`:
  ```csharp
  using CelloManager.Core.Logic.Databases;
  using CelloManager.Core.Logic.Feedback;
  using ColloManager.Services;
  using EverTask.Abstractions;
  using JetBrains.Annotations;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Logging;

  namespace CelloManager.Core.Tasks;

  [UsedImplicitly(ImplicitUseKindFlags.InstantiatedNoFixedConstructorSignature, Reason = "Registered via Reflection")]
  public class CleanUpExpiredDataTaskHandler(
      RepositoryStart repositoryStart,
      FeedbackCleanUp feedbackCleanUp,
      BackgroundWork backgroundWork,
      DatabaseCareManager databaseCare,
      [FromKeyedServices(BackEndExtensions.ServiceKey)] ErrorDispatcher errorDispatcher) : EverTaskHandler<CleanUpExpiredDataTask>
  {
      public override async Task Handle(CleanUpExpiredDataTask backgroundTask, CancellationToken cancellationToken)
      {
          // If the server stops before, the task is not finished, so that EverTask repeats it after the next start.
          await repositoryStart.Completed.WaitAsync(cancellationToken).ConfigureAwait(false);
          try
          {
              using IDisposable work = backgroundWork.Begin(BackgroundWorkKind.ExpiredData);
              await feedbackCleanUp.Run().ConfigureAwait(false);
          }
          catch (Exception e)
          {
              Logger.LogError(e, "Deleting expired data failed");
              errorDispatcher.Send(e);
          }

          // Afterwards, because deleting leaves empty space, and also if it has failed.
          await databaseCare.RunNightly().ConfigureAwait(false);
      }
  }
  ```
  `YearlyTaskRemoval.cs`:
  ```csharp
  using EverTask.Storage;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using Microsoft.Extensions.Logging;

  namespace CelloManager.Core.Tasks;

  /// <summary>
  ///     Removes the yearly task of version 3.1 and older, whose class no longer exists. EverTask would otherwise report it as
  ///     broken. Starting comes before the start of every service, so EverTask never sees the task.
  /// </summary>
  public sealed class YearlyTaskRemoval(IServiceScopeFactory scopeFactory, ILogger<YearlyTaskRemoval> logger) : IHostedLifecycleService
  {
      private const string TypePrefix = "CelloManager.Core.Tasks.CleanUpDatabaseTask,";

      public async Task StartingAsync(CancellationToken cancellationToken)
      {
          try
          {
              AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
              await using (scope.ConfigureAwait(false))
              {
                  ITaskStorage storage = scope.ServiceProvider.GetRequiredService<ITaskStorage>();

                  // Planned runs before their schedule: its removal deletes them as well, and then they could not be found.
                  QueuedTask[] tasks = await storage.Get(task => task.Type.StartsWith(TypePrefix), cancellationToken).ConfigureAwait(false);
                  foreach (QueuedTask task in tasks.OrderBy(task => task.ParentTaskId is null))
                  {
                      await storage.Remove(task.Id, cancellationToken).ConfigureAwait(false);
                  }

                  if(tasks.Length > 0)
                  {
                      logger.LogInformation(new EventId(14007, "YearlyTaskRemoved"), "The yearly task for the databases was removed");
                  }
              }
          }
          catch (Exception exception) when (exception is not OperationCanceledException)
          {
              // The server works without the removal; it is repeated at the next start.
              logger.LogError(new EventId(14008, "YearlyTaskRemovalFailed"), exception, "The yearly task for the databases could not be removed");
          }
      }

      public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

      public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

      public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

      public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

      public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
  }
  ```
- **Do not:** change the task key `Clean-Up-Expired-Data` or rename the types of the daily task; both are stored in existing databases.
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 6 tests fail: the three of `DatabaseCareApiTests` and three of `EventReconnectTests`.

### [x] Step 5: Connect the clients

- **Files:** `Host/Services/DatabaseCareManagerApi.cs`, `Client/Core/IDatabaseCareManagerApi.cs`, `Client/Core/DatabaseCareManagerApi.cs` (create); `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`, and in `Client/Core/` `ClientCoreConfig.cs`, `EventApi.cs`, `IEventApi.cs`, `IEventApiConnection.cs` (modify)
- **Read first:** `Host/Services/UpdateManagerApi.cs`, `Client/Core/UpdateManagerApi.cs`
- **Change:** use `FeedbackRetention` as the model and insert each line directly after its counterpart. Every file that needs it gets `using ColloManager.Services.Logic.Databases;`.
  - `Program.cs`: `DatabaseCareManagerApi.RegisterEndpoints(app);` after `FeedbackManagerApi.RegisterEndpoints(app);`
  - `EventsApiHelper`: constructor parameter `IDatabaseCareManager databaseCareManager` after `feedbackRetentionStore`; as the last stream `SerializeC(databaseCareManager.Status, SsEventNames.DatabaseCare)`
  - `IEventApiConnection`: `[SseEvent(SsEventNames.DatabaseCare)] IObservable<string> DatabaseCare { get; }` before `EventTick`
  - `IEventApi`: `IObservable<DatabaseCareStatus> DatabaseCare { get; }`
  - `EventApi`: field `private readonly ReplaySubject<DatabaseCareStatus> _databaseCare = new(1);`, in the list of the readers `ReadValue(connection.DatabaseCare, _databaseCare),`, and the property returns `_databaseCare.AsObservable()`
  - `ClientCoreConfig`: `collection.AddTransient(GetRestService<IDatabaseCareManagerApi>(baseUri, "api/database-care-manager"));` and `collection.AddScoped<IDatabaseCareManager, DatabaseCareManagerApi>();`
- **Code**, `Host/Services/DatabaseCareManagerApi.cs`:
  ```csharp
  using ColloManager.Services.Data;
  using ColloManager.Services.Logic.Databases;
  using ColloManager.Services.Logic.Foil.SpoolManager;
  using Microsoft.AspNetCore.Http.HttpResults;
  using Microsoft.AspNetCore.Mvc;

  namespace CelloManager.UI.Hosting.Services;

  public static class DatabaseCareManagerApi
  {
      public static void RegisterEndpoints(WebApplication application)
      {
          application.Map(
              "/api/database-care-manager",
              app =>
              {
                  app.UseRouting();
                  app.UseEndpoints(
                      api =>
                      {
                          api.MapPost("/measure", Measure);
                          api.MapPost("/compact/{runId}", Compact);
                      });
              });
      }

      private static async Task<Ok> Measure([FromServices] IDatabaseCareManager manager)
      {
          await manager.Measure().ConfigureAwait(false);
          return TypedResults.Ok();
      }

      private static async Task<Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>> Compact([FromServices] IDatabaseCareManager manager, EntityId runId)
      {
          if(!runId.IsInitialized())
          {
              return TypedResults.Problem("The id is required.", statusCode: StatusCodes.Status400BadRequest);
          }

          return await manager.Compact(runId).ConfigureAwait(false) is { } error ? TypedResults.UnprocessableEntity(error) : TypedResults.Ok();
      }
  }
  ```
  `Client/Core/IDatabaseCareManagerApi.cs`:
  ```csharp
  using ColloManager.Services.Data;
  using Observables.RestAPI;

  namespace CelloManager.UI.Hosting.Client.Core;

  [RestApi]
  public interface IDatabaseCareManagerApi
  {
      [Post("/measure")]
      Task Measure();

      [Post("/compact/{runId}")]
      Task Compact(EntityId runId);
  }
  ```
  `Client/Core/DatabaseCareManagerApi.cs`:
  ```csharp
  using System.Net;
  using ColloManager.Services.Data;
  using ColloManager.Services.Logic.Databases;
  using ColloManager.Services.Logic.Foil.SpoolManager;
  using Observables.RestAPI;

  namespace CelloManager.UI.Hosting.Client.Core;

  public sealed class DatabaseCareManagerApi(IEventApi events, IDatabaseCareManagerApi api) : IDatabaseCareManager
  {
      public IObservable<DatabaseCareStatus> Status => events.DatabaseCare;

      public Task Measure() => api.Measure();

      public async Task<ErrorMessage?> Compact(EntityId runId)
      {
          try
          {
              await api.Compact(runId).ConfigureAwait(false);
              return null;
          }
          catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
          {
              return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false) ?? new ErrorMessage("Datenbankpflege", e.Message);
          }
      }
  }
  ```
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 390 passed.

### [x] Step 6: Show the frame in the options

- **Files:** `UI/ViewModels/Databases/DatabaseCareViewModel.cs`, `UI/Components/Databases/DatabaseCarePanel.razor` (create); `UI/CelloManagerUI.cs`, `UI/_Imports.razor`, `UI/Pages/Options.razor` (modify)
- **Read first:** `UI/Components/Feedback/FeedbackRetentionPanel.razor`, `UI/Components/Updates/UpdatePanel.razor`
- **Change:**
  - `CelloManagerUI.Register`: `collection.AddScoped<DatabaseCareViewModel>();` before `collection.AddScoped<UpdateViewModel>();`, with `using CelloManager.UI.ViewModels.Databases;`
  - `_Imports.razor`: `@using CelloManager.UI.ViewModels.Databases` and `@using CelloManager.UI.Components.Databases`, each before the line for `Feedback`
  - `Options.razor`, tab "Allgemein": the frame of `AboutPanel` gets `Style="@UpperFrameStyle"`. Below it:
    ```razor
    <FlarePaper Outlined Padding="FlareSpacing.Large" Style="@FrameStyle">
        <DatabaseCarePanel/>
    </FlarePaper>
    ```
- **Critical code**, `DatabaseCareViewModel.cs`:
  ```csharp
  using System.Collections.Immutable;
  using System.Globalization;
  using ColloManager.Services;
  using ColloManager.Services.Data;
  using ColloManager.Services.Logic.Databases;
  using ColloManager.Services.Logic.Foil.SpoolManager;
  using ReactiveUI.SourceGenerators;

  namespace CelloManager.UI.ViewModels.Databases;

  /// <summary>The size of the databases and the button that compacts them.</summary>
  public sealed partial class DatabaseCareViewModel : ViewModelBase
  {
      private readonly IDatabaseCareManager _databaseCare;

      // Only the browser that started a compaction shows its result.
      private EntityId? _runId;

      public DatabaseCareViewModel(ErrorDispatcher errorDispatcher, IDatabaseCareManager databaseCare)
          : base(errorDispatcher)
      {
          _databaseCare = databaseCare;
          Status = new DatabaseCareStatus();
          _ = CompactCommand.DisposeWith(CompositeDisposable);
          databaseCare.Status.ObserveOnUserInterface().Subscribe(Receive).DisposeWith(CompositeDisposable);
      }

      /// <summary>The state of the server. All texts below are derived from it.</summary>
      [Reactive]
      public partial DatabaseCareStatus Status { get; private set; }

      /// <summary>False until the server has answered the request to measure.</summary>
      [Reactive]
      public partial bool IsMeasured { get; private set; }

      /// <summary>The reason why the server did not start the compaction.</summary>
      [Reactive]
      public partial string? Rejection { get; private set; }

      public bool IsMeasuring => !IsMeasured && Status is { IsUnreadable: false, IsCompacting: false };

      public string? UnreadableText => Status.IsUnreadable ? "Die Größe der Datenbanken lässt sich gerade nicht ermitteln." : null;

      public string? SizeText => Status.Usage is { } usage ? $"Größe aller Datenbanken: {DataSize.Format(usage.Size)}" : null;

      public string? FreeText => Status.Usage switch
      {
          null => null,
          { Free: 0 } => "Davon leer: nichts. Das Verkleinern lohnt sich gerade nicht.",
          { } usage => $"Davon leer: etwa {DataSize.Format(usage.Free)} ({(100.0 * usage.Free / usage.Size).ToString("F0", CultureInfo.CurrentCulture)} %)",
      };

      public string? SuccessText => OwnResult switch
      {
          { Gain: > 0 } result => $"Die Datenbanken sind jetzt {DataSize.Format(result.Gain)} kleiner.",
          { Failures.IsEmpty: true } => "Die Datenbanken waren schon so klein wie möglich.",
          _ => null,
      };

      public ImmutableList<string> FailureTexts
          => OwnResult is { } result ? [.. result.Failures.Select(failure => $"{failure.Database} wurde nicht verkleinert. {failure.Reason}")] : [];

      private CompactionResult? OwnResult => Status is { IsCompacting: false, LastCompaction: { } result } && result.RunId == _runId ? result : null;

      /// <summary>Called whenever the options are opened.</summary>
      public async Task Open()
      {
          // A result that was already shown would only be confusing; that of a running compaction is still expected.
          if(OwnResult is not null) _runId = null;

          Rejection = null;
          IsMeasured = false;
          try
          {
              await _databaseCare.Measure().ConfigureAwait(true);
              IsMeasured = true;
          }
          catch (Exception error)
          {
              Status = Status with { Usage = null, IsUnreadable = true };
              ErrorDispatcher.Send(error);
          }
      }

      // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
      [ReactiveCommand(CanExecute = nameof(CanCompact))]
      private async Task Compact()
      {
          EntityId? previous = _runId;
          Rejection = null;

          // Before the request, because the result can arrive before its response or although the response is lost.
          _runId = EntityId.CreateNew();
          try
          {
              if(await _databaseCare.Compact(_runId.Value).ConfigureAwait(true) is not { } error) return;

              _runId = previous;
              Rejection = error.Message;
          }
          catch (Exception error)
          {
              ErrorDispatcher.Send(error);
          }
      }

      private IObservable<bool> CanCompact()
          => this.WhenAnyValue(
              m => m.Status,
              m => m.IsMeasured,
              (status, isMeasured) => isMeasured && status is { IsCompacting: false, Usage: not null });

      private void Receive(DatabaseCareStatus status)
      {
          // The reason for the rejection no longer applies.
          if(Status.IsCompacting && !status.IsCompacting) Rejection = null;

          // After an interruption the server sends its state again, without a new request to measure.
          if(Status.IsUnreadable) IsMeasured = true;

          Status = status;
      }
  }
  ```
  `DatabaseCarePanel.razor`:
  ```razor
  @inherits ReactiveInjectableComponentBase<DatabaseCareViewModel>

  @if(ViewModel is not null)
  {
      <FlareStack>
          <FlareText Typo="TypographyScale.TitleMedium">Datenbankpflege</FlareText>
          <FlareText Typo="TypographyScale.BodySmall">
              Der Server prüft jede Nacht, ob sich das Verkleinern der Datenbanken lohnt.
          </FlareText>
          @if(ViewModel.SizeText is not null)
          {
              <FlareStack Gap="FlareSpacing.XSmall">
                  <FlareText>@ViewModel.SizeText</FlareText>
                  <FlareText>@ViewModel.FreeText</FlareText>
              </FlareStack>
          }
          @if(ViewModel.UnreadableText is not null)
          {
              <FlareAlert Severity="AlertSeverity.Warning">@ViewModel.UnreadableText</FlareAlert>
          }
          @if(ViewModel.IsMeasuring)
          {
              <FlareText>Die Größe der Datenbanken wird ermittelt …</FlareText>
          }
          @if(ViewModel.Status.IsCompacting)
          {
              <FlareText>Die Datenbanken werden gerade verkleinert. Änderungen warten, bis es fertig ist.</FlareText>
              <FlareProgressLinear aria-label="Die Datenbanken werden verkleinert"/>
          }
          <FlareStack Row>
              <CommandHelper Command="@ViewModel.CompactCommand" Context="cParam">
                  <FlareButton Variant="ButtonVariant.Filled" OnClick="cParam.OnExecute" Disabled="cParam.IsDisabled">
                      Jetzt verkleinern
                  </FlareButton>
              </CommandHelper>
          </FlareStack>
          @if(ViewModel.Rejection is not null)
          {
              <FlareAlert Severity="AlertSeverity.Warning">@ViewModel.Rejection</FlareAlert>
          }
          @if(ViewModel.SuccessText is not null)
          {
              <FlareAlert Severity="AlertSeverity.Success">@ViewModel.SuccessText</FlareAlert>
          }
          @foreach(string failure in ViewModel.FailureTexts)
          {
              <FlareAlert Severity="AlertSeverity.Error">@failure</FlareAlert>
          }
      </FlareStack>
  }

  @code {
      protected override async Task OnInitializedAsync()
      {
          await base.OnInitializedAsync();
          if(ViewModel is not null)
          {
              await ViewModel.Open();
          }
      }
  }
  ```
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 532 passed; the build shows no warning `RZ10012`.

### [ ] Step 7: Update the documentation and check everything

Everything is done except the change of `AGENTS.md`, which waits for the approval of the user.

- **Files:** `CHANGELOG.md`, `AGENTS.md`, `docs/service-specification.md`, `Src/CelloManager.UI.Hosting/README.md` (modify)
- **Change:**
  - `CHANGELOG.md`, under `Unveröffentlicht`, as the last item of `Neu`: `- Der Server pflegt seine Datenbanken jede Nacht, damit Abfragen schnell bleiben, und verkleinert sie, wenn es sich lohnt. In den Optionen zeigt der Tab „Allgemein“ unter „Datenbankpflege“ ihre Größe; „Jetzt verkleinern“ startet das sofort. Der bisherige jährliche Lauf entfällt.`
  - `AGENTS.md`: in the list of the APIs `` `/api/database-care-manager` `` after `` `/api/feedback-manager` ``; in the list of areas `` `Databases` `` before `` `Feedback` ``; under "Data safety" one new bullet at the end: ``- Register every database of the server as `ServerDatabase` in `DataModule`, so that the nightly care includes it. Work in the background that must not run beside a compaction registers itself in `BackgroundWork`.``
  - `docs/service-specification.md`: in the list of `EventId` ranges append `, 14000 care of the databases` after `13000 feedback`.
  - Host `README.md`, at the end of "Database location": `Every night at 3:00 in the time zone of the server the host updates the statistics of both databases and compacts a file if more than a quarter of it is empty. This needs free space of twice the size of the file on the same drive, and SQLite also uses the folder for temporary files. A container usually runs in UTC; set the environment variable TZ to change that.`
- **Run:** `dotnet build CelloManager.slnx`, then the four test commands, then `git diff e84169e1a0524b225f1be105a2debd63ac210f28 --stat -- "Src/*Tests*"` and `git grep -n "NotImplementedException\|CS9113\|CleanUpDatabaseTaskhandler" -- Src ":!*Tests*"`
- **Expected:** no errors and no warning `RZ10012`; the numbers in column "After the implementation"; the diff prints nothing; the search finds nothing.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--urls "http://[::]:5391" --DatabaseDirectory=<disposable folder>`. Check once on the first visit (server) and once after a reload (WebAssembly).

1. Options, tab "Allgemein": two equally wide frames with the usual gap, at 375 px and on a wide screen, in light and dark theme. The texts match the sketch in the specification.
2. "Jetzt verkleinern": works by keyboard, the result appears below the button, and the values change. A second click says that the databases were already as small as possible.
3. Two browsers: a click in one changes the values in the other, which shows no gain.
4. Stop the host while the options are open, start it again: the values return and the button can be used.
5. The tab "Meldungen" contains no warning or error about the databases or the yearly task after the start.

## Handover

Leave all changes uncommitted on `task/database-care`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because endpoints are added, and additionally:

- sets the status of `docs/features/database-care.md` to `implemented`;
- replaces `R14` in `docs/features/server-operation.md` by the text of `R14 (approved)` and removes the marked copy;
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Take care of the databases every night

After deleting expired data the daily task updates the statistics of all
databases and compacts a file if more than a quarter of it is empty. The
options show the size and the empty space; a button compacts at once.

The compaction of spools.db is an item of its queue, so other changes
wait for it. It only runs while there is no other background work. The
daily task now runs at 3:00 in the time zone of the server, not in UTC.

The yearly task is removed from existing installations before EverTask
loads its tasks, because it would report the missing class.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [ ] Contract and R11: Services tests pass unchanged (step 1)
- [ ] R2, R4, R6, R7, R9, R12, R14, R16 on the server: Core tests pass unchanged (steps 2 and 3)
- [ ] R1, R3, R5, R8, R15: `NightlyDatabaseCareTests` and `YearlyTaskRemovalTests` of the host pass unchanged (step 4)
- [ ] API and events: `DatabaseCareApiTests` and `EventReconnectTests` pass unchanged (step 5)
- [ ] R10 to R14 in the user interface: UI tests pass unchanged (step 6)
- [ ] No stub left, no `RZ10012` (step 7)
- [ ] Changelog and documentation updated, status left to the reviewer (step 7)
- [ ] UI checks reported as open
