# Jobs with parts

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because the storage with its transactions, the migration, the protection against overwriting and the serialized loading, which would otherwise need Opus, are given as code that was compiled and run against all acceptance tests; the rest follows patterns in the repository.
- **Goal:** The new page "Aufträge" replaces the paper slips: jobs with one or more parts are created, changed, deleted and completed part by part, in all browsers at once. Parts follow a renamed foil. Completed jobs are deleted after a configurable time.
- **Specification:** [docs/features/jobs.md](../../docs/features/jobs.md) R1 to R30 and all failure and boundary cases

## Acceptance criteria

`Contract`, `Manager`, `Foil`, `Retention`, `Migration`, `Api`, `Nightly`, `Events`, `Open`, `Completed`, `Form` and `Panel` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| Page | Menu item directly below "Dashboard", address `jobs`, tabs "Offen" and "Abgeschlossen" | Open `MenuShows...`, every test that opens the page |
| R1 | Required fields, limits, surrounding spaces removed | Contract `NameIsRequired`, `LimitsOfTexts...`, `SurroundingSpaces...`; Form `TooLongTexts...`, `EmptyRequiredFields...` |
| R2 | Date without time and time zone, may be in the past | Contract `DueDateAndUrgency...`, `EverythingSurvives...`; Manager `SavedJobIsComplete...` |
| R3 | Word beside the color, border around white | Open `UrgencyIsAWord...`; UI check 2 |
| R4 | The same number twice | Manager `SameNumber...` |
| R5 | 1 to 20 parts in the order of the input, the last one stays | Contract `JobHasOneToTwenty...`; Manager `PartsAreAdded...`; Form `PartsCanBeAdded...` |
| R6 | Optional label, otherwise "Teil 1" and so on | Contract `LimitsOfTexts...`; Open `RowShowsEverything...` |
| R7 | Required foil from a searchable list, sorted like the foil view | Form `FoilsAreSearchable...`, `EmptyRequiredFields...`; Contract `EveryFieldIsChecked` |
| R8 to R10 | Sides, size and number of sheets with their limits | Contract `EveryField...`, `SizeIs...`, `NumberOfSheets...`; Form `NewJobIsSaved...`, `InvalidNumbers...`; Open `RowShows...` |
| R11 | Saving locked for missing or invalid input, only invalid input explained, checked again by the server | Form `EmptyRequiredFields...`, `InvalidNumbers...`, `TooLongTexts...`; Manager `InvalidJob...`; Api `ReasonOfARejection...`, `IncompleteRequest...` |
| R12 | Only open jobs can be edited; completed parts are visible but locked, also on the server | Form `CompletedPartsAreShown...`; Manager `CompletedPartsMustStay...`, `CompletedJobCannot...`, `TimesOfCompletion...`; Completed `CompletedJobCanBeDeleted` |
| R13 | Removing the last open part completes the job, announced before | Form `RemovingTheLastOpenPart...`; Manager `RemovingTheLastOpenPart...` |
| R14 | No saving over a change, a completed part or a renamed foil; the reason is shown and the input stays | Manager `OnlyOneOfTwoForms...`, `CompletingOrReopening...`; Foil `RenamingPrevents...`, `ChangedAmount...`; Form `RejectionIsExplained...`, `OpenJobIsChanged...` |
| R15 | Order of the rows | Open `RowsAreSorted...` |
| R16 | "überfällig" by the day of the browser, only for open parts | Open `OnlyOpenPartsOfLateJobs...` |
| R17 | Changes appear everywhere without reloading | Open `ChangesFromOtherBrowsers...`; Api `ChangesArrive...`; Events `Jobs_Stay...`, `Reconnect_Subscribes...`; Manager `EveryChangeIsPublished...`; UI check 6 |
| R18 | Completing and undoing parts; the job follows | Manager `JobIsCompletedWithItsLastPart...`, `AllPartsCompleted...`; Open `PartIsCompleted...`, `LastPartMoves...`; Completed `Reopening...` |
| R19 | The stock never changes | Manager `JobsDoNotChangeTheStock` |
| R20, R21 | Newest first, day of each part, steps of 50 | Manager `CompletedJobsAreRead...`, `VersionOfTheCompleted...`; Completed `RowsName...`, `OlderJobs...`, `ChangesKeep...` |
| R22 | Question with name and number of parts, final | Open `DeletingAsks...`; Completed `CompletedJobCanBeDeleted`; Manager `DeletedJob...` |
| R23 | Foil, orders and all parts change only together | Foil `OpenAndCompletedParts...`, `FailedRename...`, `ConcurrentRename...` |
| R24 | Deleted foil: the name stays and open parts are marked; nothing is locked | Foil `DeletedFoil...`; Open `OnlyOpenPartsName...`, `FoilsAreNotMissing...`; Form `DeletedFoilStays...` |
| R25 | 1 to 120 months, default 24; open jobs are never deleted | Contract `RetentionIs...`; Retention `OnlyExpired...`, `InvalidRetention...`; Panel `TimeIsSaved...`, `InvalidTime...` |
| R26 | The time of the last completion counts, undoing starts anew | Retention `ReopenedJob...`; Contract `RetentionEnds...` |
| R27 | Same daily run, own period, failures do not affect each other or the care of the databases | Nightly, both tests; Retention `RetentionStored...` |
| R28 | The number is named before a shorter period is saved | Panel `ShorterTime...`; Retention `OnlyAdditionally...` |
| R29 | Every browser can change the period | Panel, every test; Api `ClientCanDoEverything` |
| R30 | No input in the log, in warnings and in errors | Manager `InputNeverAppears...`; Open `DeletedJobIsExplained...`; UI check 7 |
| Saving fails; double click; lost answer | The input stays; only one job | Form `FailedSaving...`, `SecondClick...`, `LateAnswer...`; Manager `RepeatedRequests...`, `AttemptAfterALostAnswer...`, `FailedDatabase...` |
| Deleted or completed while being edited | Explained, nothing saved | Manager `DeletedJob...`, `CompletedJobCannot...`; Form `RejectionIsExplained...` |
| Two browsers complete the same part | The first time counts, no error | Manager `FirstTimeCounts...` |
| Completing, undoing or deleting fails or the job is gone | Message, old state, new attempt | Open `FailedAction...`, `DeletedJobIsExplained...`, `FailedDeletion...` |
| Foil deleted while the dialog is open; no foils yet | Stays selected and marked; reference to the editor | Form `DeletedFoilStays...`, `WithoutFoils...` |
| Renaming fails | Everything keeps the old name | Foil `FailedRename...` |
| Very long texts | They wrap, the page does not grow | Open `LongTextsBreak`; UI check 3 |
| Unusable stored period | Nothing is deleted, warning in the log | Retention `UnusableRetention...` |
| Page open past midnight | "überfällig" may be missing until the next change | Accepted by the specification, nothing to check |
| Older database | Extended at the start, nothing else changed | Migration, both tests |
| Narrow windows | Cards instead of the table | Open `NarrowWindows...`, `ListFollows...`; UI check 3 |

## Scope

Paths are relative to `Src`. `Services` is `ColloManager.Services`, `Core` is `CelloManager.Core`, `Data` is `CelloManager.Data`, `UI` is `CelloManager.UI`, `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** in `Services/Logic/Jobs/` `Job.cs`, `JobPart.cs`, `JobResult.cs`, `JobRetention.cs`, `JobRules.cs`, `SaveJobRequest.cs`; in `Core/Logic/Jobs/` `JobManager.cs`, `JobCleanUp.cs`, `JobRetentionStore.cs`; in `Client/Core/` `JobManagerApi.cs`, `EventApi.cs`; `UI/Pages/JobsPage.razor`. Remove the `#pragma warning disable CS9113` pairs of the stubs.
- **Modify:** `Data/SpoolDataBase.cs`, `Data/Migrations/SpoolDataBaseModelSnapshot.cs` (by the tool); `Core/Data/SpoolRepository.cs`, `Core/Logic/LogicModule.cs`, `Core/Tasks/CleanUpExpiredDataTaskHandler.cs`; `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`; `Client/Core/ClientCoreConfig.cs`, `Client/wwwroot/client.css`; `UI/CelloManagerUI.cs`, `UI/_Imports.razor`, `UI/Layout/MainLayout.razor`, `UI/Pages/Options.razor`; the documents of step 9
- **Create:** `Data/JobDb.cs`, `Data/JobPartDb.cs`, `Data/Migrations/<timestamp>_AddJobs.cs` with its designer file; `Core/Data/JobStore.cs`, `Core/Data/Converter/JobMapper.cs`; `Host/Services/JobManagerApi.cs`; in `UI/ViewModels/Jobs/` `JobTexts.cs`, `JobFoils.cs`, `JobRowModel.cs`, `JobPartEditorViewModel.cs`, `JobEditorViewModel.cs`, `CompletedJobsViewModel.cs`, `JobsViewModel.cs`, `JobRetentionViewModel.cs`; in `UI/Components/Jobs/` `JobUrgencyMark.razor`, `JobActions.razor`, `JobMenu.razor`, `JobTable.razor`, `JobCards.razor`, `JobList.razor`, `OpenJobsPanel.razor`, `CompletedJobsPanel.razor`, `JobPartForm.razor`, `JobForm.razor`, `JobDialogs.razor`, `JobRetentionPanel.razor`
- **Already complete in the commit of the tests:** the other types in `Services/Logic/Jobs`, `SsEventNames`, `SerializerContext`, `IJobManagerApi`, `IEventApi`, `IEventApiConnection`.
- **Unchanged:** existing migrations and tables, packages, `StockLedger`, `CleanUpExpiredDataTask` and its schedule, the data export, the dashboard, `docs/features/jobs.md`.
- **Out of scope:** everything under "Abgrenzung" in the specification.

## Decisions, facts and assumptions

- **Where jobs live:** in `spools.db`, in the tables `Jobs` and `JobParts`. `JobStore` belongs to `SpoolRepository`, because renaming a foil must change foil, orders, history and jobs in one transaction. `SpoolRepository` hands its part of the rename to `JobStore.Rename`. The gate of the store is always taken after the one of the repository and never the other way round, so no deadlock is possible. Caches and streams change only after the commit.
- **Detecting changes (R14):** every job has a version, a random id that changes with every saving, completing and undoing and, for open jobs, with the renaming of one of its foils. The form sends the version on which it is based; the server saves only if it is still stored. A change of the stock or of another foil does not touch it.
- **Repeated saving:** the form creates the id of the job once and a new version for every attempt. It sends all versions it knows (`BasedOn`): the one at the opening and those of its earlier attempts. The server recognizes a repeated request by its version, and a new attempt after a lost answer by `BasedOn`.
- **Completed parts:** the server takes the times of completion from the database, never from the browser, and rejects a request that changes or omits a completed part.
- **Streaming:** the open jobs are one value (`JobList`) in the shared event stream, because their number is small and the page always needs all of them. Completed jobs can grow without a limit, so they are loaded page by page; `JobList.CompletedVersion` tells open pages to load them again.
- **Wide and narrow windows:** one row model for both. From 1280 px (`Breakpoint.Lg`) a table, below it cards, because the menu stands beside the page and leaves too little room for seven columns. Nothing scrolls horizontally.
- **R30:** reasons of rules are fixed texts without the input. The log gets only ids, counts and outcomes. Snackbars and everything given to `ErrorDispatcher` are fixed texts as well, because the page "Meldungen" collects them. Only the delete question names the job; it is never logged.
- **409:** a change that conflicts with the stored state answers 409 with the `JobResult`. This is new for the API and is added to `docs/service-specification.md`.
- **Plain contracts:** texts and numbers of a job are plain types checked by `JobRules`, like those of the feedback. The JSON with an invalid value must reach the server's check and come back with a reason.
- **Assumptions (details not in the specification):**
  - R13: a job completed by removing its last open part is completed at the time of saving; the retention starts then.
  - The menu "⋮" of a completed job contains only "Löschen", because R12 excludes editing.
  - Deleting a job that another browser has already deleted needs no message.
  - If a first attempt to create a job was stored, its answer was lost and another browser deleted the job in the meantime, the next attempt creates it again. It cannot be told from a first attempt.
  - If loading the completed jobs fails, the tab says so and offers "Erneut laden".
  - Foils are marked as missing only once the list of foils has arrived.
  - Leaving the page discards an open dialog. Saving and undoing need no snackbar; only the completion of a job is announced.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases. `dotnet ef` uses the design-time factory `Src/CelloManager.Data/Design/DatabaseBuilder.cs` with `:memory:`; run only the two `dotnet ef` commands of step 2, never `database update`.
- CelloManager may be running and lock the `bin` folder of the host. Never stop it; stop and report instead.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, `ConfigureAwait(true)` in view models, no local time of the server.
- `GET` endpoints never change state.
- Never log numbers, names, customers or labels of jobs, and never put them into an exception, a snackbar or `ErrorDispatcher`.
- MVVM: checks and derived values in the view model, commands through `CommandHelper`. `CommandHelper` awaits commands, so a command that calls the server catches every exception and sends it to `ErrorDispatcher`.
- Flare parameters: use only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German and exactly as given here, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/jobs-with-parts`; **base branch:** `develop`
- **Commit:** `282de6f628475fec4f207514b2fbe0ca03fd8d0b`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/JobContractTests.cs` (Contract)
  - `Src/CelloManager.Core.Tests/Jobs/`: `JobManagerTests.cs` (Manager), `JobFoilTests.cs` (Foil), `JobRetentionTests.cs` (Retention), `JobMigrationTests.cs` (Migration), `JobFixture.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `JobApiTests.cs` (Api), `NightlyJobCleanUpTests.cs` (Nightly), `EventReconnectTests.cs` (Events)
  - `Src/CelloManager.UI.Tests/`: `OpenJobsTests.cs` (Open), `CompletedJobsTests.cs` (Completed), `JobFormTests.cs` (Form), `JobRetentionPanelTests.cs` (Panel), `JobTestContext.cs`, `FakeJobManager.cs`, `EditorTestContext.cs`, `UndoSettingsPanelTests.cs`
- **Command:** `dotnet test --project <project>`. Run the projects one after the other; under the load of parallel runs, existing tests of `CelloManager.Core.Tests` can exceed their time limits.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 272 passed | 300, 27 failed | `NotImplementedException` | 300 passed |
| `Src/CelloManager.Core.Tests` | 745, 737 passed, 8 skipped | 787, 42 failed, 8 skipped | `NotImplementedException`; migration missing | 779 passed, 8 skipped |
| `Src/CelloManager.UI.Tests` | 553 passed | 618, 66 failed | `NotImplementedException`; menu entry and frame not found | 618 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 456 passed | 481, 21 failed | 404 instead of 400; `IJobManager` and `JobCleanUp` not registered; events missing | 481 passed |

- Three tests that existed before now fail on purpose: `UndoSettingsPanelTests.FrameStandsBetweenOrderLevelsAndOrderMail` expects the fifth frame, `EventReconnectTests.Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce` two more streams. `FeedbackMigrationTests` no longer expects its migration to be the last one and passes.
- Already passing as regression guards: Contract `DueDateAndUrgencyAreReadable` and the six cases of Api `ForeignWebsite_MayNotChangeAnything`.
- The planner made all tests pass with a trial implementation in a temporary worktree, which has been removed. The numbers after each step come from replaying the steps in this order. The 8 skipped tests were skipped before as well.

## Preflight

1. `git branch --show-current` prints `task/jobs-with-parts`.
2. `git status --short` prints nothing.
3. `git diff 282de6f628475fec4f207514b2fbe0ca03fd8d0b -- Src` prints nothing.
4. `dotnet build CelloManager.slnx` succeeds, and the four test commands give the numbers in column "Now".

## Steps

### [x] Step 1: Complete the contracts

- **Files:** in `Services/Logic/Jobs/` `Job.cs`, `JobPart.cs`, `JobResult.cs`, `JobRetention.cs`, `JobRules.cs`, `SaveJobRequest.cs` (modify)
- **Follow the pattern in:** `Services/Logic/Feedback/FeedbackRules.cs`, `FeedbackRetention.cs`
- **Change:** replace every `throw`.
  - `JobPart`: `IsOpen` and `Job.IsOpen` are `Completed is null`; `FoilId` is `SpoolData.CreateId(FoilName, FoilCategory)`.
  - `JobResult`: the three properties are initialized with their outcome (`{ get; } = new(...)`); `Done` sets `IsCompleted`, `Invalid` the reason.
  - `JobRetention`: `FindProblem` returns null from `MinMonths` to `MaxMonths`, otherwise `Der Wert muss zwischen 1 und 120 liegen.` with the limits from the constants. `IsExpired` is `completed.AddMonths(Months) <= now`.
  - `JobRules`: texts are measured after `Trim()`; null is valid except for the name. The checks return
    - `CheckName`: `Bitte eine Nummer oder einen Namen eingeben.` for null, empty or white space;
    - too long texts: `Es sind höchstens {limit} Zeichen erlaubt.`;
    - `CheckSize`: `Der Wert muss zwischen 1 und 200 liegen.`, then `Es ist höchstens eine Nachkommastelle erlaubt.` unless `decimal.Round(size, 1) == size`;
    - `CheckSheets`: `Der Wert muss zwischen 1 und 1.000.000 liegen.`, the limit formatted by `ToString("N0", GermanCulture.Culture)`;
    - `CheckParts`: `Ein Auftrag hat 1 bis 20 Teile.` for a wrong number, `Ein Teil ist doppelt vorhanden.` for two equal ids, otherwise the first problem of a part in this order: label, `Bitte eine Folie wählen.` if the value of the foil's name or category is empty (the predefined empty instances pass the validation of the types), `Es werden eine oder zwei Seiten kaschiert.` unless `Sides` is 1 or 2, width, length, sheets.
  - `JobRules.Normalize`: null for null, empty or white space, otherwise trimmed.
  - `Job.Normalize`: trims `Name` and applies `JobRules.Normalize` to `Customer` and every `Label`.
- **Critical code**, `Job`:
  ```csharp
  public bool IsComplete()
      => Id.IsInitialized()
      && Version.IsInitialized()
      && Name is not null
      && Parts is not null
      && Parts.TrueForAll(part => part is not null && part.Id.IsInitialized() && part.FoilName is not null && part.FoilCategory is not null);

  public string? FindProblem()
      => JobRules.CheckName(Name)
      ?? JobRules.CheckCustomer(Customer)
      ?? (Enum.IsDefined(Urgency) ? null : "Die Dringlichkeit ist unbekannt.")
      ?? JobRules.CheckParts(Parts);
  ```
  `SaveJobRequest`:
  ```csharp
  public bool IsComplete() => Job is not null && Job.IsComplete() && BasedOn is not null && BasedOn.TrueForAll(version => version.IsInitialized());
  ```
- **Do not:** put the input into a reason; reasons are logged.
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests`
- **Expected:** 300 passed.

### [x] Step 2: Create the tables

- **Files:** `Data/JobDb.cs`, `Data/JobPartDb.cs`, the migration (create), `Data/SpoolDataBase.cs` (modify)
- **Read first:** `Src/CelloManager.Data/FeedbackDb.cs`, the migration `*_AddFeedback.cs` and its designer file
- **Change:** create the entities; add `DbSet<JobDb> Jobs` and `DbSet<JobPartDb> JobParts` to `SpoolDataBase` like the other sets. Run `dotnet restore CelloManager.slnx`, then in the folder `Src/CelloManager.Data` `dotnet ef migrations add AddJobs`. Give the class the name pattern and the two `#pragma` pairs of `AddFeedback`, also in the designer file.
- **Critical code**, entities (namespaces `System.ComponentModel.DataAnnotations`, `System.ComponentModel.DataAnnotations.Schema`, `Microsoft.EntityFrameworkCore`):
  ```csharp
  /// <summary>One job with its parts.</summary>
  [Index(nameof(Completed))]
  public sealed class JobDb
  {
      [Key]
      [MaxLength(36)]
      public string Id { get; init; } = string.Empty;

      /// <summary>Changes with every change of the job or its parts.</summary>
      [MaxLength(36)]
      public string Version { get; set; } = string.Empty;

      [MaxLength(50)]
      public string Name { get; init; } = string.Empty;

      [MaxLength(100)]
      public string? Customer { get; init; }

      public DateOnly DueDate { get; init; }

      public int Urgency { get; init; }

      /// <summary>UTC ticks, because SQLite cannot sort a DateTimeOffset. Null while the job is open.</summary>
      public long? Completed { get; set; }

      // Without the attribute, a second column would be created, because the name of the key does not follow the convention.
      [ForeignKey(nameof(JobPartDb.JobId))]
      public List<JobPartDb> Parts { get; init; } = [];
  }

  /// <summary>One part of a job. The id is unique only within the job, because the browser creates it.</summary>
  [PrimaryKey(nameof(JobId), nameof(Id))]
  [Index(nameof(SpoolId))]
  public sealed class JobPartDb
  {
      [MaxLength(36)]
      public string JobId { get; init; } = string.Empty;

      [MaxLength(36)]
      public string Id { get; init; } = string.Empty;

      public int Position { get; init; }

      [MaxLength(50)]
      public string? Label { get; init; }

      /// <summary>Follows from name and category. The foil may have been deleted.</summary>
      [MaxLength(36)]
      public string SpoolId { get; init; } = string.Empty;

      [MaxLength(100)]
      public string Name { get; init; } = string.Empty;

      [MaxLength(100)]
      public string Category { get; init; } = string.Empty;

      public int Sides { get; init; }

      public decimal Width { get; init; }

      public decimal Length { get; init; }

      public int Sheets { get; init; }

      /// <summary>Null while the part is open.</summary>
      public DateTimeOffset? Completed { get; set; }
  }
  ```
  The generated `Up` creates exactly the tables `Jobs` and `JobParts` (key `JobId`, `Id`; foreign key `JobId` with `ReferentialAction.Cascade`) and the indexes `IX_JobParts_SpoolId` and `IX_Jobs_Completed`.
- **Do not:** accept a column `JobDbId`; it means that the attribute `ForeignKey` is missing. Do not edit another migration or write the snapshot by hand.
- **Run:** `dotnet ef migrations has-pending-model-changes` in `Src/CelloManager.Data`, then `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** no changes since the last migration; 41 tests fail, all in `CelloManager.Core.Tests.Jobs`; `JobMigrationTests.ModelMatchesTheMigrations` passes.

### [x] Step 3: Store, check and delete jobs

- **Files:** `Core/Data/Converter/JobMapper.cs`, `Core/Data/JobStore.cs` (create); `Core/Data/SpoolRepository.cs`, `Core/Logic/LogicModule.cs`; in `Core/Logic/Jobs/` `JobRetentionStore.cs`, `JobManager.cs`, `JobCleanUp.cs` (modify)
- **Read first:** `Core/Data/StockLedger.cs`, `Data/DataOperationManager.cs`, `Data/DatabaseWorkitem.cs`, in `Core/Logic/Feedback/` `FeedbackRetentionStore.cs`, `FeedbackCleanUp.cs`, `FeedbackManager.cs`
- **`JobMapper`:** static extension methods `Job FromDatabase(this JobDb)` and `JobDb ToDatabase(this Job)`, property by property. Ids as `Value.ToString("D", CultureInfo.InvariantCulture)` and back with `EntityId.Parse`; the urgency as `int`; `Job.Completed` as `UtcTicks` and back as `new DateTimeOffset(ticks, TimeSpan.Zero)`; `Position` is the index in `Parts`, and reading sorts by it; `SpoolId` is `FoilId`; foil names back with `SpoolName.From` and `SpoolCategory.From`.
- **`JobStore`:** `public sealed class JobStore(DataOperationManager manager, ErrorDispatcher errorDispatcher, TimeProvider timeProvider) : IDisposable`. Every change decides on the stored state inside its transaction and publishes the open jobs as they are stored afterwards. Use the code below. In addition:
  - `public IObservable<JobList> Jobs => _jobs.ObserveOn(Scheduler.Default);`
  - `Create(Job job, IReadOnlyCollection<EntityId> basedOn)` and `Update(...)` call `Save` with `isNew` true or false.
  - `Dispose` disposes the subject and the gate.
  - Namespaces: `System.Collections.Immutable`, `System.Globalization`, `System.Reactive.Concurrency`, `System.Reactive.Linq`, `System.Reactive.Subjects`, `CelloManager.Core.Data.Converter`, `CelloManager.Data`, `ColloManager.Services`, `ColloManager.Services.Data`, `ColloManager.Services.Logic.Jobs`, `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Storage`.
- **Critical code**, `JobStore`:
  ```csharp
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
  ```
  Saving:
  ```csharp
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
  ```
  Renaming, deleting and reading pages:
  ```csharp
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
  ```
- **`SpoolRepository`:** add the field below beside `_ledger`, the property `public JobStore Jobs => _jobs;`, and `await _jobs.Init().ConfigureAwait(false);` after `_ledger.Init` in `Init`. In `Rename(EntityId oldId, Optional<SpoolData> old, SpoolData renamed, StockMovementDb[] movements)` replace the work item and `manager.RunItem(workItem)` by `await _jobs.Rename(oldId, renamed, async db => ...).ConfigureAwait(false);` with the same body, in which `SaveWithHistory(db, oldId, renamed)` becomes `StockLedger.Rename(db, oldId, renamed)`. Delete `SaveWithHistory` and the unused `using Microsoft.EntityFrameworkCore.Storage;`. The changes of the caches after it stay as they are.
  ```csharp
  [Dispose] private readonly JobStore _jobs = new(manager, errorDispatcher, timeProvider ?? TimeProvider.System);
  ```
- **`JobRetentionStore`:** like `FeedbackRetentionStore`, with `SerializerContext.Instance.JobRetention` and the existing `OptionKey`. No stored value means `JobRetention.Default`; an unreadable or invalid one makes `GetStored` return null and `Retention` send the default, and is logged as a warning. No exception may leave the stream, because it would end the event connection.
- **`JobManager`:**
  - `Create` and `Update`: `!request.IsComplete()` gives `JobResult.Invalid("Der Auftrag ist unvollständig.")`; then `Normalize()` and `FindProblem()`, whose reason is returned as `Invalid`; then the store.
  - `CompletePart`, `ReopenPart` and `Delete` call the store. `GetCompleted` passes `Math.Clamp(count, 1, int.MaxValue - 1)`.
  - `SaveRetention` returns `new ErrorMessage("Aufbewahrung von Aufträgen", problem)` for an invalid value. `CountExpiring` returns 0 for an invalid value, otherwise the jobs that are expired with the given period but not with the stored one; with an unusable stored period all expired ones count.
- **`JobCleanUp.Run`:** does nothing without a usable period, otherwise `RemoveCompleted` with one value of `timeProvider.GetUtcNow()` for all jobs.
- **Log entries**, all `Information` except where stated: 16000 `JobSaved` (id, number of parts, outcome), 16001 `JobPartCompleted` and 16002 `JobPartReopened` (ids, outcome), 16003 `JobDeleted` (id, only if deleted), 16004 `JobRejected` (`Debug`, the reason), 16005 `JobRetentionSaved` (months), 16006 `JobRetentionUnusable` (`Warning`), 16007 `ExpiredJobsDeleted` (count).
- **`LogicModule`:** register `JobRetentionStore`, `JobCleanUp` and `IJobManager` with `JobManager` as singletons, after `FeedbackCleanUp`.
- **Do not:** swap the two statements in `Rename`: after the parts have changed, the old name no longer leads to the jobs. Do not take the gate of the spool repository inside `JobStore`.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 779 passed, 8 skipped.

### [x] Step 4: Delete expired jobs daily

- **File:** `Core/Tasks/CleanUpExpiredDataTaskHandler.cs` (modify)
- **Change:** add the constructor parameter `JobCleanUp jobCleanUp` after `feedbackCleanUp`. Replace the `try`/`catch` in `Handle` by the code below; the waiting before and `databaseCare.RunNightly()` after it stay.
- **Critical code:**
  ```csharp
  using (backgroundWork.Begin(BackgroundWorkKind.ExpiredData))
  {
      await Delete("feedback", feedbackCleanUp.Run).ConfigureAwait(false);
      await Delete("jobs", jobCleanUp.Run).ConfigureAwait(false);
  }
  ```
  New method of the class:
  ```csharp
  // A failure must not keep the others from running.
  private async Task Delete(string kind, Func<Task> cleanUp)
  {
      try
      {
          await cleanUp().ConfigureAwait(false);
      }
      catch (Exception e)
      {
          Logger.LogError(e, "Deleting expired data failed: {Kind}", kind);
          errorDispatcher.Send(e);
      }
  }
  ```
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 18 tests fail: 15 in `JobApiTests`, 3 in `EventReconnectTests`. `NightlyJobCleanUpTests` pass.

### [x] Step 5: Connect the browser

- **Files:** `Host/Services/JobManagerApi.cs` (create); `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`; in `Client/Core/` `EventApi.cs`, `JobManagerApi.cs`, `ClientCoreConfig.cs` (modify)
- **Follow the pattern in:** `Host/Services/OrderLevelManagerApi.cs` and `FeedbackManagerApi.cs`; `Client/Core/FeedbackManagerApi.cs`
- **Endpoints** under `/api/job-manager`, matching `IJobManagerApi`:

  | Endpoint | Response |
  | --- | --- |
  | `POST /create`, `PUT /update` with `SaveJobRequest` | 400 problem details if `!request.IsComplete()`, otherwise by outcome |
  | `PUT /complete/{job}/{part}`, `PUT /reopen/{job}/{part}` | 400 if an id is not initialized, otherwise by outcome |
  | `DELETE /delete/{job}` | 400 if the id is not initialized, 200 or 404 |
  | `GET /completed/{count:int}`, `GET /expiring/{months:int}` | 200 with `CompletedJobs` or the number |
  | `PUT /retention` with `JobRetention` | 200 or 422 with `ErrorMessage` |

  By outcome: `Done` 200 with the `JobResult`; `NotFound` 404; `Invalid` 422 with `new ErrorMessage("Auftrag", reason)`; `Changed` and `AlreadyCompleted` 409 with the `JobResult`.
- **Host:** register the endpoints in `Program.cs` after `FeedbackManagerApi`. Inject `IJobManager jobManager` into `EventsApiHelper` and add `SerializeC` for `jobManager.Jobs` (`SsEventNames.Jobs`) and `jobManager.Retention` (`SsEventNames.JobRetention`) after the retention of the feedback.
- **Client:**
  - `EventApi`: two `ReplaySubject` with buffer 1, `ReadValue` for both streams of the connection, and the two properties as `AsObservable()`, each beside those of `FeedbackRetention`.
  - `JobManagerApi`: streams from `events`. Saving, completing and undoing translate `ApiException`: 404 to `JobResult.NotFound`, 409 to the `JobResult` in the content (`GetContentAsAsync`, otherwise `JobResult.Changed`), 422 to `JobResult.Invalid` with the message of the `ErrorMessage` in the content. `Delete` returns false for 404. `SaveRetention` returns the `ErrorMessage` of 422. All other exceptions pass.
  - `ClientCoreConfig`: `GetRestService<IJobManagerApi>(baseUri, "api/job-manager")` and the scoped `IJobManager`, each after its counterpart of the feedback.
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 481 passed.

### [x] Step 6: Prepare the view models of the page

- **Files:** in `UI/ViewModels/Jobs/` `JobTexts.cs`, `JobFoils.cs`, `JobRowModel.cs`, `JobPartEditorViewModel.cs`, `JobEditorViewModel.cs`, `CompletedJobsViewModel.cs`, `JobsViewModel.cs` (create); `UI/CelloManagerUI.cs` (modify)
- **Read first:** in `UI/ViewModels/` `ViewModelBase.cs`, `Foil/FoilOption.cs`, `Foil/CustomOrderViewModel.cs`, `Feedback/FeedbackListViewModel.cs`, `Feedback/FeedbackEditorViewModel.cs`; `UI/IBrowserTimeZone.cs`; `Services/ReadySpoolSorter.cs`
- **`JobTexts`** (public static), all formats with `GermanCulture.Culture` except the date field:
  - `GetName(JobUrgency)`: `Normal`, `Eilig`, `Dringend`. `Format(DateOnly)`: `dd.MM.yyyy`. `Format(int)`: `N0`. `FormatSize(JobPart)`: `{width} × {length} cm` with `0.#`. `GetFoil(name, category)`: `{name} {category}`, the name first as in the mockup of the specification.
  - `ToField(DateOnly)` and `DateOnly? FromField(string?)`: `yyyy-MM-dd` with the invariant culture, null for anything else.
  - `CompletedMessage`: `Der Auftrag ist fertig und steht jetzt unter „Abgeschlossen“.`; `NotFoundMessage`: `Diesen Auftrag oder dieses Teil gibt es nicht mehr.`
  - `GetRejection(JobResult)`: `NotFound` `Diesen Auftrag gibt es nicht mehr. Die Eingaben wurden nicht gespeichert.`; `Changed` `Der Auftrag wurde inzwischen geändert. Bitte abbrechen und erneut „Bearbeiten“ wählen.`; `AlreadyCompleted` `Der Auftrag wurde inzwischen abgeschlossen. Die Eingaben wurden nicht gespeichert.`; otherwise the reason, or `Die Eingaben sind ungültig.`
- **Critical code**, `JobFoils` (internal static; both the page and the form use it):
  ```csharp
  // Typed, because StartWith([]) would start with no value instead of with an empty collection.
  private static readonly IReadOnlyCollection<ReadySpoolModel> None = [];

  /// <summary>
  ///     All foils in the order of the foil view. Sends nothing while the foils are loading or a lost connection is restored,
  ///     because the cache is empty then although the server has foils.
  /// </summary>
  public static IObservable<IReadOnlyList<FoilOption>> Watch(ISpoolManager spoolManager)
      => spoolManager.CurrentSpools.ObserveOnUserInterface()
                     .ToCollection()
                     .StartWith(None)
                     .CombineLatest(spoolManager.Count.ObserveOnUserInterface(), (spools, count) => (Spools: spools, Count: count.Value))
                     .Where(state => state.Spools.Count > 0 || state.Count == 0)
                     .Select(state => Sort(state.Spools));
  ```
  Afterwards `Sort` orders by category with `ReadySpoolSorter.CategorySorter`, then by name with `ReadySpoolSorter.NameSorter`, and creates a `FoilOption` for each.
- **`JobRowModel`**, `public sealed record JobRowModel(Job Job, JobPart Part, string PartName)`, one part as a row or a card. `PartName` is the label or `Teil {number}` (`internal static string GetDefaultName(int index)`). Further properties: `(EntityId Job, EntityId Part) Key`, because ids of parts are unique only within a job; `IsOverdue`, `IsFoilMissing`, `CompletedText`; `UrgencyText`, `DueText`, `Foil`, `Sheets`, `Size`, `SidesText` (`1 Seite`, `2 Seiten`), `Description` (`{job name}, {part name}`).
  ```csharp
  public static ImmutableList<JobRowModel> CreateOpen(IEnumerable<Job> jobs, IReadOnlySet<EntityId>? foils, DateOnly today)
      =>
      [
          .. jobs.OrderByDescending(job => job.Urgency)
                 .ThenBy(job => job.DueDate)
                 .ThenBy(job => job.Name, NameComparer)
                 .ThenBy(job => job.Id.Value)
                 .SelectMany(Create)
                 .Select(row => row with
                                {
                                    IsOverdue = row.Part.IsOpen && row.Job.DueDate < today,
                                    IsFoilMissing = row.Part.IsOpen && foils is not null && !foils.Contains(row.Part.FoilId),
                                }),
      ];
  ```
  `NameComparer` is `StringComparer.Create(GermanCulture.Culture, true)`. `CreateCompleted(IEnumerable<Job> jobs, TimeZoneInfo timeZone)` keeps the order of the server and sets `CompletedText` to the day of the part in that time zone.
- **`JobPartEditorViewModel(ErrorDispatcher, JobPart? part)`:** reactive `Title`, `Label`, `FoilOption? Foil`, `Sides` (1), `decimal? Width`, `decimal? Length`, `int? Sheets`, `IsFoilMissing`; derived `LabelError`, `WidthError`, `LengthError`, `SheetsError` from `JobRules`, null for an empty field. `IsLocked` is true for a completed part. `Changes` is a `WhenAnyValue` of all inputs as `IObservable<Unit>`. `IsValid` is calculated from the input itself. `CheckFoil(IReadOnlyCollection<FoilOption>? foils)` marks the foil as missing if the part is not locked, a foil is selected and the known foils do not contain it. `ToPart()` keeps the id of the part or the one created with the editor.
- **`JobEditorViewModel(ErrorDispatcher, ISpoolManager, Job? job, Func<JobEditorViewModel, Task> save)`**, one instance per opened dialog: reactive `Name`, `Customer`, `DueDate` (text of the date field, empty for a new job), `Urgency`, `Parts` (one empty part for a new job), `Foils` (null until loaded), `Rejection`; derived `NameError` (null while empty), `CustomerError`, `CompletesJob` (all parts are locked). `Title` is `Neuer Auftrag` or `Auftrag bearbeiten`. `AddPart` is possible below `JobRules.MaxParts`, `RemovePart(part)` with more than one part and ignores locked ones; both number the titles again with `GetDefaultName`. The constructor fills `Foils` from `JobFoils.Watch(spoolManager)` and combines `ChangedParts()` with `WhenAnyValue(m => m.Foils)` to call `CheckFoil` for every part. `Dispose` disposes the parts.
  ```csharp
  // The version at the opening and those of all attempts to save, whose answers may have been lost.
  private ImmutableList<EntityId> _basedOn;
  // In the constructor: _basedOn = job is null ? [] : [job.Version];

  /// <summary>Only for valid input. Every call is a new attempt to save.</summary>
  public SaveJobRequest CreateRequest()
  {
      EntityId version = EntityId.CreateNew();
      Job job = new(_id, version, Name ?? string.Empty, Customer, JobTexts.FromField(DueDate).GetValueOrDefault(), Urgency, Parts.ConvertAll(part => part.ToPart()));
      SaveJobRequest request = new(job.Normalize(), _basedOn);
      _basedOn = _basedOn.Add(version);
      return request;
  }

  // Uses the input itself, because the errors are updated by separate subscriptions.
  private IObservable<bool> CanSave()
      => this.WhenAnyValue(m => m.Name, m => m.Customer, m => m.DueDate, IsValid)
             .CombineLatest(ChangedParts(), (isValid, parts) => isValid && parts.TrueForAll(part => part.IsValid));

  private static bool IsValid(string? name, string? customer, string? dueDate)
      => JobRules.CheckName(name) is null && JobRules.CheckCustomer(customer) is null && JobTexts.FromField(dueDate) is not null;

  // Sends the parts whenever they or their input change.
  private IObservable<ImmutableList<JobPartEditorViewModel>> ChangedParts()
      => Observable.Switch(this.WhenAnyValue(m => m.Parts).Select(parts => parts.Select(part => part.Changes).Merge().Select(_ => parts)));
  ```
- **`CompletedJobsViewModel(ErrorDispatcher, IJobManager, IBrowserTimeZone)`:** reactive `Rows`, `HasOlder`, `IsLoaded`, `HasFailed`. `Open()` resets everything to the first page and returns the subscription to `Jobs`, which calls `Refresh`. Commands: `ShowOlder` (only with `HasOlder`) sets `_wanted = _shown.Count + JobRules.PageSize` and loads; `Retry` loads.
  ```csharp
  // All requests run one after the other; whatever arrives in the meantime is only noted.
  private bool _isLoading;
  private int _wanted = JobRules.PageSize;
  private EntityId? _wantedVersion;
  private (EntityId? Version, int Count) _shown;

  private void Refresh(EntityId version)
  {
      _wantedVersion = version;
      _ = Load();
  }

  // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
  private async Task Load()
  {
      if(_isLoading)
      {
          return;
      }

      _isLoading = true;
      HasFailed = false;
      try
      {
          TimeZoneInfo timeZone = await _timeZone.Get().ConfigureAwait(true);
          while (_shown != (_wantedVersion, _wanted))
          {
              await LoadNext(timeZone).ConfigureAwait(true);
          }
      }
      catch (Exception error)
      {
          HasFailed = true;
          ErrorDispatcher.Send(error);
      }
      finally
      {
          _isLoading = false;
      }
  }

  private async Task LoadNext(TimeZoneInfo timeZone)
  {
      (EntityId? Version, int Count) wanted = (_wantedVersion, _wanted);
      CompletedJobs completed = await _jobManager.GetCompleted(wanted.Count).ConfigureAwait(true);
      if(wanted != (_wantedVersion, _wanted))
      {
          return;
      }

      Rows = JobRowModel.CreateCompleted(completed.Jobs, timeZone);
      HasOlder = completed.HasOlder;
      IsLoaded = true;
      _shown = wanted;
  }
  ```
- **`JobsViewModel(ErrorDispatcher, IJobManager, ISpoolManager, CompletedJobsViewModel completed, IBrowserTimeZone, TimeProvider, ISnackbarService)`**, scoped, so it outlives the page:
  - Reactive `Rows`, `IsLoaded`, `Editor`, `IsEditorOpen`, `DeleteQuestion`, `IsDeleteDialogOpen`; property `Completed`.
  - `IDisposable Open()` returns a session: `Completed.Open()`, `JobFoils.Watch` (ids through `SpoolData.CreateId`), `Jobs` and, on disposal, closing and clearing both dialogs and the editor. The time zone comes from `IBrowserTimeZone.Get()`. Whenever one source arrives, the rows are created again; without jobs or time zone nothing happens, without foils they are passed as null. Today is `_timeProvider.GetUtcNow()` in that time zone.
  - `Create` and `Edit(row)` open a new editor held in a `SerialDisposable`, `CancelEdit` closes it.
  - `Save(editor)`, passed to the editor: clear `Rejection`; `editor.CreateRequest()`; `Create` or `Update` by `editor.IsNew`; any outcome except `Done` sets `Rejection` from `JobTexts.GetRejection`. After `Done` close the dialog only if `ReferenceEquals(Editor, editor)`, because the answer may arrive after another dialog was opened. An exception goes to `ErrorDispatcher` and leaves the dialog open.
  - `Complete(row)` and `Reopen(row)`: any outcome except `Done` shows `NotFoundMessage` as a warning in a snackbar. The rows change only with the next list of the server.
  - After saving, completing and undoing, `result.IsCompleted` shows `CompletedMessage` as `SnackbarSeverity.Success`.
  - `Delete(row)` opens the question `„{name}“ mit {1 Teil | n Teilen} wird endgültig gelöscht.`; `ConfirmDelete` closes it and deletes; `CancelDelete` closes it.
- **`CelloManagerUI.Register`:** `JobsViewModel` and `CompletedJobsViewModel` as scoped after the view models of the feedback, and `collection.TryAddSingleton(TimeProvider.System);` (namespace `Microsoft.Extensions.DependencyInjection.Extensions`), because the browser has none.
- **Do not:** write `StartWith([])` in `JobFoils`; it binds to `params T[]` and starts with no value, so the form would wait forever without foils. Do not use the derived errors for `CanSave`; they are updated by separate subscriptions.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** the build succeeds without errors; 66 tests fail as before.

### [x] Step 7: Build the page

- **Files:** in `UI/Components/Jobs/` all components of the scope except `JobRetentionPanel.razor` (create); `UI/Pages/JobsPage.razor`, `UI/_Imports.razor`, `UI/Layout/MainLayout.razor`, `Client/wwwroot/client.css` (modify)
- **Read first:** `UI/Pages/FeedbackPage.razor`, `UI/Components/Feedback/FeedbackDialogs.razor`, `FeedbackCards.razor`, `UI/Components/CommandHelper.razor`; `UI/Components/Foil/StockHistoryPanel.razor` (`FlareDataGrid`), `CustomOrderForm.razor` (`FlareSelect`)
- **Imports and menu:** add `CelloManager.UI.ViewModels.Jobs` and `CelloManager.UI.Components.Jobs` to `_Imports.razor`. Add `<FlareNavLink Href="jobs">Aufträge</FlareNavLink>` directly below the dashboard.
- **Hierarchy:** `JobsPage` (route `/jobs`, `ReactiveInjectableComponentBase<JobsViewModel>`) opens the session in `OnInitialized` before `base.OnInitialized()` and disposes it in `Dispose(bool)`. All other components are `ReactiveComponentBase` of the view model they get.
  - `JobsPage`: `InAppPageTitle` "Aufträge"; centered filled button "Neuer Auftrag"; `FlareTabs` with `open` "Offen" (`OpenJobsPanel`) and `completed` "Abgeschlossen" (`CompletedJobsPanel` with `ViewModel.Completed` and the parameter `JobsViewModel? Actions`); `JobDialogs`.
  - `OpenJobsPanel`: until `IsLoaded` a `FlareProgressCircular` with the `aria-label` "Die Aufträge werden geladen"; without rows `FlareEmptyState` "Keine offenen Aufträge"; otherwise `JobList`.
  - `CompletedJobsPanel`: the rows; otherwise, once loaded, "Keine abgeschlossenen Aufträge"; otherwise, unless failed, the progress. Below it, if failed, an error alert "Die abgeschlossenen Aufträge konnten nicht geladen werden." with "Erneut laden"; otherwise, with `HasOlder`, "Ältere anzeigen".
  - `JobList` chooses by the width; `JobTable` and `JobCards` get `Rows` and `bool IsCompletedList`.
  - `JobUrgencyMark`: `<span aria-hidden="true">` with the classes of the CSS below and the word beside it.
- **`JobList`**, critical because Flare is not used this way elsewhere:
  ```razor
  <FlareMediaQuery Context="breakpoint" InitialBreakpoint="Breakpoint.Lg">
      @if(breakpoint >= Breakpoint.Lg)
      {
          <JobTable ViewModel="ViewModel" Rows="Rows" IsCompletedList="IsCompletedList"/>
      }
      else
      {
          <JobCards ViewModel="ViewModel" Rows="Rows" IsCompletedList="IsCompletedList"/>
      }
  </FlareMediaQuery>
  ```
- **`JobTable`:** `FlareDataGrid` with `RowKey="@(row => row.Key)"`, `TableAriaLabel` "Offene Aufträge" or "Abgeschlossene Aufträge", `Dense`, `Presentation="DataGridPresentation.Table"` and the row class `job-completed` for a completed part of an open job (`RowClassFunc`).
  - Columns, open: Dringlichkeit, Termin (below it "überfällig"), Auftrag (below it the customer), Teil, Folie (below it "gibt es nicht mehr"), Seiten, Bogen (`{Sheets} · {Size}`, below it `JobActions` with the menu). Completed: Abgeschlossen (`CompletedText`) instead of the first two.
  - Both warnings have `Color="FlareColor.Error"`. Everything except the warnings and the buttons has the class `job-text`.
  - Entered texts have the style `min-width: 4.5rem; overflow-wrap: anywhere`; sheets and "gibt es nicht mehr" have `white-space: nowrap`. With these values the table fits beside the menu at 1280 px.
- **`JobCards`:** one `FlareCard` per row with the same class. From top to bottom: urgency and date (or the day of completion); "überfällig"; `{name} · {customer}` with `JobMenu` beside it; part; `{Foil} · {SidesText}`; "gibt es nicht mehr"; `{Sheets} Bogen · {Size}`; `JobActions` without the menu. Entered texts have the style `overflow-wrap: anywhere; min-width: 0`.
- **`JobActions`** (`Row`, `bool ShowMenu`): an open part has the tonal button "Erledigt". A completed one has the text button "Rückgängig", in an open job after the text "✓ Erledigt" (`white-space: nowrap`). All buttons `Size="FlareSize.Sm"`, `AriaLabel` `{Description}: Erledigt` or `: Rückgängig`.
- **`JobMenu`** (`Row`), with `@using Flare.Icons`: `Label` is `Weitere Aktionen für {name}`. The `ChildContent` has one `FlareMenuItem` inside a `CommandHelper` for each entry: "Bearbeiten" (only for open jobs) and "Löschen". `FlareMenu` is not used elsewhere yet; without the attributes of the activator nothing opens:
  ```razor
  <FlareMenu Anchor="MenuAnchor.BottomEnd" AriaLabel="@Label">
      <Activator Context="activator">
          <FlareIconButton Size="FlareSize.Sm" Icon="FlareIcons.MoreVert" AriaLabel="@Label" @attributes="activator.Attributes"/>
      </Activator>
  ```
- **`JobDialogs`:** the form dialog with `Title` of the editor and `CloseOnScrimClick="false"`, `JobForm` and the save button with `@key="ViewModel.Editor"`, buttons "Abbrechen" and "Speichern"; the dialog "Auftrag löschen?" with `CloseOnEsc`, the question with `overflow-wrap: anywhere`, buttons "Abbrechen" and "Löschen".
- **`JobForm`**, all text fields `Immediate`: "Nummer oder Name" (`Required`), "Kunde (freiwillig)", "Liefertermin" (`Type="date"`, `Required`), `FlareRadioGroup` "Dringlichkeit" (`Inline`) with a `JobUrgencyMark` inside each `FlareRadio`. With `Foils is { Count: 0 }` an info alert: "Es gibt noch keine Folien. Sie werden im Editor angelegt." with the word "Editor" as `FlareLink` to `editor`. Then every part with `@key="part"` in an outlined `FlarePaper` with `role="group"` and `aria-label` of its title, beside the title "Entfernen" (`AriaLabel` `{Title}: Entfernen`, also disabled for a locked part), and `JobPartForm`. Then "Teil hinzufügen"; with `CompletesJob` the info alert "Alle übrigen Teile sind erledigt. Mit dem Speichern ist der Auftrag abgeschlossen."; the rejection as an error alert.
- **`JobPartForm`**, everything disabled for a locked part, which starts with "✓ Erledigt. Änderungen sind erst nach „Rückgängig“ in der Liste möglich.": "Bezeichnung (freiwillig)"; "Folie"; `FlareRadioGroup` of `int` "Kaschierte Seiten" with 1 and 2; `FlareNumericField` of `decimal?` "Breite, quer zur Folie" and "Länge, entlang der Folie" (`Suffix="cm"`, `Step="0.1"`) and of `int?` "Bogenzahl", all `Required Immediate SelectAllOnFocus`. The errors go to `ErrorText`.
  ```razor
  <FlareSelect TValue="FoilOption" Label="Folie" Required Placeholder="Folie wählen" Searchable NoResultsText="Keine Folie gefunden" Disabled="ViewModel.IsLocked"
               Items="Foils" ItemLabel="@(foil => JobTexts.GetFoil(foil.Name, foil.Category))" GroupBy="@(foil => foil.Category.Value)"
               @bind-Value="ViewModel.Foil" HelperText="@(ViewModel.IsFoilMissing ? "Diese Folie gibt es nicht mehr." : null)"/>
  ```
- **CSS**, before the comment that starts with `/* The app bar cuts off what does not fit.`:
  ```css
  /* The color of the plastic sleeve that the paper slips used. The word stands beside it, and the border keeps white visible. */
  .job-urgency {
      display: inline-block;
      flex: none;
      width: 1em;
      height: 1em;
      border: 1px solid currentColor;
      background: #ffffff;
  }

  .job-urgency--rush {
      background: #ffd600;
  }

  .job-urgency--urgent {
      background: #d50000;
  }

  /* A completed part of an open job. Its buttons stay as they are. */
  .job-completed .job-text {
      opacity: 0.6;
  }
  ```
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** no warning `RZ10012`; 11 tests fail: 10 in `JobRetentionPanelTests` and `UndoSettingsPanelTests.FrameStandsBetweenOrderLevelsAndOrderMail`.

### [x] Step 8: Set the retention time in the options

- **Files:** `UI/ViewModels/Jobs/JobRetentionViewModel.cs`, `UI/Components/Jobs/JobRetentionPanel.razor` (create); `UI/CelloManagerUI.cs`, `UI/Pages/Options.razor` (modify)
- **Follow the pattern in:** `UI/ViewModels/Feedback/FeedbackRetentionViewModel.cs`, `UI/Components/Feedback/FeedbackRetentionPanel.razor`
- **Change:** the same behavior with `IJobManager`, but without the access of the server PC: the field is enabled once the value is loaded, and the button always exists. Texts: title "Aufbewahrung von Aufträgen"; "Abgeschlossene Aufträge löscht der Server nach dieser Frist automatisch. Offene bleiben immer erhalten."; field "Abgeschlossene Aufträge löschen nach" with the suffix "Monaten"; "Bitte einen Wert eingeben." for an empty field; "Die Frist wurde gespeichert."; dialog "Frist verkürzen?" with "Mit dieser Frist ist 1 abgeschlossener Auftrag abgelaufen. Der Server löscht ihn dann endgültig." or "Mit dieser Frist sind {n} abgeschlossene Aufträge abgelaufen. Der Server löscht sie dann endgültig." and the buttons "Abbrechen" and "Frist speichern". Saving first asks `CountExpiring`; 0 saves at once. Values from other browsers never replace unsaved input. `ErrorMessage` is in `ColloManager.Services.Logic.Foil.SpoolManager`.
- **Registration and page:** scoped after `CompletedJobsViewModel`. In the tab "Cello Manager" of `Options.razor` the frame of `FeedbackRetentionPanel` gets `UpperFrameStyle`, and a frame with `FrameStyle` and `JobRetentionPanel` follows it.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 618 passed.

### [x] Step 9: Update the documentation and check everything

- **Files:** `CHANGELOG.md`, `AGENTS.md`, `docs/service-specification.md`, `docs/ideas.md`, in `docs/features/` `app-layout.md`, `foil-editor.md`, `feedback.md`, `database-care.md` (modify)
- **Change**, German in `CHANGELOG.md` and `docs/features`, otherwise English:
  - `CHANGELOG.md`, `Unveröffentlicht`, new heading `### Neu`:
    > - Die neue Seite „Aufträge“ ersetzt die Auftragszettel aus Papier. Ein Auftrag hat einen Liefertermin, eine Dringlichkeit und ein oder mehrere Teile mit Folie, Format und Bogenzahl. Die Liste zeigt alle offenen Teile nach Dringlichkeit und Termin; „Erledigt“ hakt ein Teil ab, und fertige Aufträge wechseln in den Tab „Abgeschlossen“. Wird eine Folie umbenannt, ändern sich die Aufträge mit. Der Bestand ändert sich durch Aufträge nicht. Abgeschlossene Aufträge löscht der Server nach einer Frist, die in den Optionen im Tab „Cello Manager“ festgelegt wird (anfangs 24 Monate).
  - `AGENTS.md`: `/api/job-manager` after `/api/feedback-manager` in the list of endpoints; `Jobs` after `Https` in the list of areas.
  - `docs/service-specification.md`: append `16000 jobs` to the used ranges of `EventId`; add a row to the table of responses after 404: `| Request conflicts with the stored state, for example because it has changed since the input was started | 409 with the result | Returns the result |`.
  - `docs/ideas.md`, entry 1: "group of 6 steps" becomes "group of 5 steps". Remove step 1 "Jobs with parts" with all its sub-items and renumber the others from 1. Insert before "Steps:" the sentence "Jobs with parts exist already, see `docs/features/jobs.md`. The remaining steps build on them." Remove "needs Jobs with parts" from the steps Finishing, Manual order and Show consumption; the other needs stay. In Show consumption replace the open question by: the length of the sheet runs along the foil (`docs/features/jobs.md`, R9); open is whether to add waste. Entry 4: "needs delivery note scanning". Keep the decisions of the user and the other entries.
  - `app-layout.md`: a row after "Dashboard" in the table of the menu: `| Aufträge | `jobs` | [Aufträge](jobs.md) |`; in the row of the options tab "Cello Manager" append `[Frist für Aufträge](jobs.md#aufbewahrung)`.
  - `foil-editor.md`: R11: open orders and all jobs, also completed parts, follow the new name and category; foil, orders and jobs are changed only together; link to [Aufträge](jobs.md). New boundary case after the one of the foil with an open order: a foil needed by a job is deleted; the part keeps the name and is marked as "gibt es nicht mehr" while it is open.
  - `feedback.md`, decision on EverTask: the same task also deletes completed jobs ([Aufträge](jobs.md), R27); their period stays separate.
  - `database-care.md`, where it links the feedback for the expired data: name the jobs as well ([Aufträge](jobs.md), R27).
- **Do not:** change `docs/features/jobs.md`; its status belongs to the reviewer.
- **Run:** `dotnet build CelloManager.slnx`, then the four test commands, then `git diff 282de6f628475fec4f207514b2fbe0ca03fd8d0b --stat -- "Src/*Tests*"`, `git grep -n "NotImplementedException\|CS9113" -- Src ":!*Tests*"` and `git grep -n "Jobs with parts" -- docs/ideas.md`
- **Expected:** no errors and no warning `RZ10012`; the numbers in column "After the implementation"; the first two searches print nothing; the last one prints only the sentence that they exist.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--urls "http://[::]:5391" --DatabaseDirectory=C:\Temp\cello`. Its database is migrated by this. Check once on the first visit (server) and once after a reload (WebAssembly), through the computer name instead of `localhost`.

1. Create a job with two parts using only the keyboard: every field, the searchable foil and both buttons can be reached; "Speichern" closes the dialog and the rows appear. In a German browser the sizes accept a comma.
2. Light and dark theme: the three colors can be told apart, the white field has a border, and a completed part of an open job is paler but readable.
3. At 1600, 1280, 960, 375 and 320 px: the table from 1280 px, cards below, no horizontal scrolling and nothing hidden, also with a number of 50 and a customer of 100 characters without spaces.
4. Complete the parts one after the other: the first stays with "✓ Erledigt" and "Rückgängig", the last one moves the job to "Abgeschlossen" with a snackbar. "Rückgängig" there brings it back.
5. Options, tab "Cello Manager": five equally wide frames with equal gaps; a shorter period with expired jobs asks first.
6. Two browsers: a change in one appears in the other. Edit the same job in both: the second "Speichern" explains that the job has changed and keeps the input. Renaming its foil in the editor has the same effect, and the rows show the new name.
7. After the checks neither the log of the server nor the page "Meldungen" contains a number, customer or label.

## Handover

Leave all changes uncommitted on `task/jobs-with-parts`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because endpoints are added, and additionally:

- sets the status of `docs/features/jobs.md` to `implemented`;
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Add jobs with parts

The new page replaces the paper slips for laminating. A job has a date of
delivery, an urgency and up to 20 parts with their foil, sheet size and
number of sheets. Parts are completed one by one in the list, and a
finished job moves to its own tab, where this can be undone.

The jobs belong to the spool repository, so that a renamed foil changes
foil, orders, history and jobs in one transaction. Every job has a
version, which keeps a form from overwriting changes made since it was
opened and makes repeated requests harmless.

The daily task also deletes completed jobs after a period of their own.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [x] R1, R2, R4 to R6, R8 to R14, R18 to R30 and the older database on the server: Services and Core tests pass unchanged (steps 1 to 3)
- [x] R27: `NightlyJobCleanUpTests` pass unchanged (step 4)
- [x] R11, R17, R29 through HTTP: `JobApiTests` and `EventReconnectTests` pass unchanged (step 5)
- [x] The page and the user interface of R1 to R24 and R30: `OpenJobsTests`, `CompletedJobsTests` and `JobFormTests` pass unchanged (steps 6 and 7)
- [x] The user interface of R25, R28, R29: `JobRetentionPanelTests` and `UndoSettingsPanelTests` pass unchanged (step 8)
- [x] Existing migrations unchanged, model and migration match (step 2)
- [x] No stub left, no `RZ10012` (step 9)
- [x] Changelog and documentation updated, status left to the reviewer (step 9)
- [x] UI checks reported as open
