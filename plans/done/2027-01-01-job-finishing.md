# Finishing of job parts

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because every risky part (null-safe contract, migration, change detection of the options panel, layout of the table) is decided here and was compiled and run against all acceptance tests; the rest follows named patterns.
- **Goal:** The options hold a list of types of finishing ("Weiterverarbeitung"). Up to ten of them can be selected for each part of a job, and the job list shows them in a column of their own.
- **Specification:** [docs/features/jobs.md](../../docs/features/jobs.md): the addition to R30, R31 to R40 and every other passage marked `(approved)`

## Acceptance criteria

`Contract`, `Core`, `Panel`, `Form`, `List`, `Api` and `Events` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R30 addition | No entry of the list or of a part in the log, in warnings or in error messages, also not through a deserialization error | Contract `TextOfTheObjectsContainsNoEntry`; Core `EntriesAreNeitherLoggedNorReported`, `UnusableListCounts...`; Panel `FailedRequest...`; UI check 7 |
| R31 | At most 30 entries, empty at first, 1 to 50 characters, trimmed, unique without regard to case | Contract `ListHasUpToThirty...`, `EmptyEntries...`, `LimitOfTheLength...`, `SurroundingSpaces...`; Core `ListStartsEmpty...`; Panel `EmptyListStands...`, `AtMostThirty...` |
| R32 | Add, rename, remove and move; valid only after "Speichern", then in every browser; locked and explained input; checked again by the server | Panel `AddedRenamedMoved...`, `FirstAndLast...`, `EmptyEntryLocks...`, `TooLongEntry...`, `DuplicatesAre...`, `AllEntriesCanBeRemoved`, `RejectionIsShown...`; Core `InvalidList...`, `EveryChange...`; Api `ClientCanChange...`, `IncompleteFinishing...`, `ChangesArrive...`; Events, all changed tests |
| R33 | Every browser can change the list | Api `ClientCanChange...`; Panel, every test |
| R34 | Up to 10 entries for each part, optional, no text of one's own | Contract `PartHasUpToTen...`, `JobIsChecked...`; Core `TooManyEntries...`; Form `SelectionIsOptional...`, `EleventhEntry...` |
| R35 | The part stores the texts; changes of the list leave stored parts alone | Core `TextsOfTheParts...`, `ChangesOfTheList...`, `CompletedPartKeeps...`; Contract `SelectionSurvives...` |
| R36 | Order of the list at the time of the change, missing entries behind | Form `SelectedEntriesAreSaved...`, `MissingEntriesStandBehind...` |
| R37 | Missing entries are named only for open parts, lock nothing and cannot be selected again; no note in the list | Form `EntryRemovedWhile...`, `DeselectedMissing...`, `CompletedPartIsLocked...`, `NothingIsCalledMissing...`; List `RemovedEntry...` |
| R38 | Shown in both tabs, as table and card; empty cell or no line without a selection | List `TableHasItsOwn...`, `CardNames...` |
| R39 | Sides below the foil; "⋮" alone in the last column at every width | List `TableHasItsOwn...`, `MenuIsAlone...`; UI check 3 |
| R40 | Only shown, nothing is calculated or booked | No code for it; existing `JobManagerTests.JobsDoNotChangeTheStock` |
| Older jobs | Readable, without a selection; older program versions can still add parts | Core `ExistingJobs...`, `PreviousVersion...`; Contract `MissingSelection...` |
| Entry renamed or removed while the dialog is open | Stays selected and named, saving is possible | Form `EntryRemovedWhile...` |
| Two browsers change the list | Unsaved input stays; the last saving counts | Panel `ChangesFromOtherBrowsers...`, `AddedEmptyEntry...` |
| Saving the list fails | Snackbar, the input stays | Panel `FailedRequest...` |
| Stored list unusable | Empty, warning without entries, parts keep their texts | Core `UnusableListCounts...` |
| Very long entries | They wrap, the page does not grow | List `LongEntriesWrap`; UI checks 2 and 3 |
| Empty list | The dialog refers to the options; an existing selection stays visible | Form `EmptyListRefers...`, `SelectionStaysVisible...` |
| Change detection (R14) | Selections are compared by their texts | Contract `EqualityDepends...`; Core `CompletedPartKeeps...` |

## Scope

Paths are relative to `Src`. `Services` is `ColloManager.Services`, `Core` is `CelloManager.Core`, `Data` is `CelloManager.Data`, `UI` is `CelloManager.UI`, `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** `Services/Logic/Jobs/FinishingList.cs`, `JobPart.cs`; `Core/Logic/Jobs/JobFinishingStore.cs`, `JobManager.cs`; `Client/Core/JobManagerApi.cs`, `EventApi.cs`. Remove the `#pragma warning` pairs for `CS9113`.
- **Modify:** `Services/Logic/Jobs/Job.cs`, `JobRules.cs`; `Data/JobPartDb.cs`, `Data/Migrations/SpoolDataBaseModelSnapshot.cs` (by the tool); `Core/Data/Converter/JobMapper.cs`; `Client/Core/IJobManagerApi.cs`, `Client/wwwroot/client.css`; `Host/Services/EventsApiHelper.cs`, `Host/Services/JobManagerApi.cs`; `UI/CelloManagerUI.cs`, `UI/Pages/Options.razor`; in `UI/ViewModels/Jobs/` `JobsViewModel.cs`, `JobEditorViewModel.cs`, `JobPartEditorViewModel.cs`, `JobRowModel.cs`; in `UI/Components/Jobs/` `JobForm.razor`, `JobPartForm.razor`, `JobTable.razor`, `JobCards.razor`, `JobActions.razor`; `CHANGELOG.md`, `docs/ideas.md`, `docs/features/app-layout.md`
- **Create (new files):** `Data/Migrations/<timestamp>_AddJobFinishing.cs` with its designer file; in `UI/ViewModels/Jobs/` `JobFinishingEntryViewModel.cs`, `JobFinishingViewModel.cs`; in `UI/Components/Jobs/` `JobFinishingPanel.razor`, `JobFinishingRow.razor`
- **Already complete in the commit of the tests:** `IJobManager`, `SsEventNames`, `SerializerContext`, `IEventApi`, `IEventApiConnection`, the registration in `LogicModule`.
- **Unchanged:** existing migrations, packages, `JobStore`, `OptionsRepository`, `JobRetentionPanel`, `docs/features/jobs.md`, `AGENTS.md` and `docs/service-specification.md` (no new API path, no new way to the client).
- **Out of scope:** everything under "Abgrenzung" in the specification; the English accessible name "Clear" of Flare's "✕" on a chip (the app has no localization of Flare).

## Decisions, facts and assumptions

- **Where the list lives:** in the options of `spools.db` under the key `JobFinishing`, like the retention, and in the existing `IJobManager`, event stream and `/api/job-manager`.
- **One type for both:** `FinishingList` is the list of the options and the selection of a part. Its name is part of the stored data of the options.
- **The server does not compare a selection with the list.** An entry removed while the dialog is open must stay storable (R37). The server checks number, length, empty and equal entries; the user interface ensures that only entries of the list can be selected (R34).
- **Equality:** a record compares an `ImmutableList` by reference. `FinishingList` therefore has its own equality, otherwise the server would reject every save of a job with a completed part, and the streams would repeat themselves.
- **Missing JSON:** the generated serializer sets an `init` property to null when the JSON has none. `JobPart.Finishing` therefore replaces null by the empty list. `{}` as the list itself gives `Entries` null, which `IsComplete` recognizes.
- **Comparison:** the list ignores case (R31). A selection is compared exactly, because a part may keep "ARBEIT A" after the list was changed to "Arbeit A".
- **Database:** a column with a JSON array. EF generates the default `[]`, so existing rows stay valid and an older program version can still add parts.
- **Table layout (measured in a browser at 1280, 1400, 1600 and 1920 px):** the column of the menu has no title and no `Width`. Any `Width` makes Flare switch the whole table to a fixed layout with equally wide columns. At 1280 px the table only fits if "gibt es nicht mehr" may wrap, if amount and size may stand below each other and if entered texts have a minimum width of 4.25 rem.
- **Height of the selection:** Flare 0.75.0 gives the field of `FlareMultiSelect` a fixed height, so that a second row of chips leaves it. One rule in `client.css` turns the height into a minimum. It is the only `FlareMultiSelect` in the app.
- **Escape** closes the drop-down but not the dialog; the arrow keys, Space and Enter select entries. Both work without extra code.
- **Assumptions (details not in the specification):** an empty list with a selection keeps the field and adds the reference to the options; several notes stand behind each other in the same helper text; the limit is named as soon as ten entries are selected.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases. `dotnet ef` uses the design-time factory `Src/CelloManager.Data/Design/DatabaseBuilder.cs` with `:memory:`; run only the commands of step 2, never `database update`.
- CelloManager may be running and lock the `bin` folder of the host. Never stop it; stop and report instead.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, `ConfigureAwait(true)` in view models.
- Never log an entry, and never put one into an exception, a snackbar, an `ErrorMessage` or `ErrorDispatcher`.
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

- **Task branch:** `task/job-finishing`; **base branch:** `develop`
- **Commit:** `bd8b8f7589b672596fff475366d20cc45f43b4dd`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/FinishingContractTests.cs` (Contract)
  - `Src/CelloManager.Core.Tests/Jobs/`: `JobFinishingTests.cs` (Core), `JobFixture.cs`
  - `Src/CelloManager.UI.Tests/`: `JobFinishingPanelTests.cs` (Panel), `JobFinishingFormTests.cs` (Form), `JobFinishingListTests.cs` (List), `OpenJobsTests.cs`, `UndoSettingsPanelTests.cs`, `FakeJobManager.cs`, `EditorTestContext.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `JobApiTests.cs` (Api), `EventReconnectTests.cs` (Events)
- **Command:** `dotnet test --project <project>`. Run the projects one after the other; under the load of parallel runs, existing tests can exceed their time limits.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 300 passed | 315, 13 failed | `NotImplementedException`; selection null after JSON without it | 315 passed |
| `Src/CelloManager.Core.Tests` | 787, 779 passed, 8 skipped | 805, 18 failed, 8 skipped | `NotImplementedException`; column missing | 797 passed, 8 skipped |
| `Src/CelloManager.UI.Tests` | 623 passed | 656, 35 failed | frame, field and column not found | 656 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 481 passed | 488, 10 failed | `NotImplementedException`; 404 instead of 400; event missing | 488 passed |

- Five tests that existed before now fail on purpose: `OpenJobsTests.RowShowsEverythingAboutThePart` (sides below the foil), `UndoSettingsPanelTests.FrameStandsBetweenOrderLevelsAndOrderMail` (sixth frame), `EventReconnectTests.Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce` (one more stream), `JobApiTests.ChangesArriveInEveryBrowser` (the new event).
- Already passing as regression guards: Contract `MissingSelectionIsEmpty(isNull: False)` and `TextOfTheObjectsContainsNoEntry`.
- `EditorTestContext` now waits up to five seconds for an expected state, because `CompletedJobsTests.ChangesKeepTheShownNumberOfJobs` draws 100 rows and exceeded one second beside other tests.
- The planner replayed the steps below in this order in a temporary worktree; the numbers after each step come from there. In one of its runs the existing test `ServerLogStreamTests.RejectedCrossOriginRequestIsReported` failed once and passed in every other run; if only this one fails, run the project once more and report it.

## Preflight

1. `git branch --show-current` prints `task/job-finishing`.
2. `git status --short` prints nothing.
3. `git diff bd8b8f7589b672596fff475366d20cc45f43b4dd -- Src` prints nothing.
4. `dotnet build CelloManager.slnx` succeeds, and the four test commands give the numbers in column "Now".

## Steps

### [x] Step 1: Complete the contracts

- **Files:** in `Src/ColloManager.Services/Logic/Jobs/` `FinishingList.cs`, `JobPart.cs`, `JobRules.cs`, `Job.cs` (modify)
- **Change:**
  - `JobRules`: new `public static string? CheckFinishing(string? entry)` beside `CheckLabel`, which returns `CheckLength(entry, FinishingList.MaxEntryLength)`. `CheckPart` checks `part.Finishing.FindSelectionProblem()` last.
  - `FinishingList`, keeping its comments:
    - `IsComplete`: `Entries` is not null and contains no null.
    - `Normalize`: every entry trimmed, same order.
    - `FindProblem`: more than `MaxEntries` gives `Die Liste hat höchstens 30 Einträge.`, the number taken from the constant; then the common checks with `StringComparer.OrdinalIgnoreCase`.
    - `FindSelectionProblem`: more than `MaxSelected` gives `Ein Teil hat höchstens 10 Einträge.`, likewise; then the common checks with `StringComparer.Ordinal`.
    - Common checks in a private method, in this order: an empty or white entry gives `Ein Eintrag ist leer.`; then the first problem of `JobRules.CheckFinishing`; then equal entries give `Ein Eintrag ist doppelt vorhanden.` Use separate `if` statements, no nested conditional operator.
    - Equality by the texts and their order, see below. Both methods must accept `Entries` being null.
  - `JobPart.Finishing` as below.
  - `Job.IsComplete`: every part also needs `part.Finishing.IsComplete()`. `Job.Normalize`: every part also gets `Finishing = part.Finishing.Normalize()`.
- **Critical code:**
  ```csharp
  public FinishingList Finishing { get; init => field = value ?? FinishingList.Empty; } = FinishingList.Empty;
  ```
  ```csharp
  public bool Equals(FinishingList? other)
      => other is not null
      && (ReferenceEquals(Entries, other.Entries)
       || Entries is not null && other.Entries is not null && Entries.SequenceEqual(other.Entries, StringComparer.Ordinal));
  ```
  `GetHashCode` adds every entry of `Entries ?? []` with `StringComparer.Ordinal` to a `HashCode`.
- **Do not:** put an entry into a returned text, or override `ToString`.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/ColloManager.Services.Tests` and `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** build without errors; Services 315 passed; Core 805 with 17 failed, all in `JobFinishingTests`, where only `TooManyEntriesAreRejected` passes.

### [x] Step 2: Store the selection

- **Files:** `Src/CelloManager.Data/JobPartDb.cs`, `Src/CelloManager.Core/Data/Converter/JobMapper.cs` (modify); `Src/CelloManager.Data/Migrations/<timestamp>_AddJobFinishing.cs` and `.Designer.cs` (create, by the tool); `Src/CelloManager.Data/Migrations/SpoolDataBaseModelSnapshot.cs` (modify, by the tool)
- **Change:**
  - `JobPartDb`: `public List<string> Finishing { get; init; } = [];` directly before `Completed`, with the comment that it is stored as a JSON array.
  - `JobMapper`: to the contract `Finishing = new FinishingList([.. part.Finishing])` in an object initializer behind the constructor call; to the database `Finishing = [.. part.Finishing.Entries]`.
  - Create the migration from `Src/CelloManager.Data`: `dotnet restore`, then `dotnet ef migrations add AddJobFinishing`.
  - Put the class names in both new files between the `#pragma warning disable`/`restore` lines for `MA0048` and `S101`, as in the two files of `20270101205653_AddJobs`.
- **Critical code:** `Up` must contain exactly this operation, and `Down` only the matching `DropColumn`; do not edit the operations:
  ```csharp
  migrationBuilder.AddColumn<string>(
      name: "Finishing",
      table: "JobParts",
      type: "TEXT",
      nullable: false,
      defaultValue: "[]");
  ```
- **Do not:** change an existing migration or run `dotnet ef database update`.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.Core.Tests`, then `git status --short Src/CelloManager.Data`
- **Expected:** Core 805 with 13 failed: `ListStartsEmptyAndSurvivesARestart`, `EveryChangeIsSentOnce`, `InvalidListIsRejectedAndTheOldOneStays`, `ChangesOfTheListLeaveStoredPartsAlone`, `EntriesAreNeitherLoggedNorReported` and the eight cases of `UnusableListCountsAsEmptyAndIsLoggedWithoutItsContent`. Git lists `JobPartDb.cs`, the snapshot and the two new files.
- **If it fails:** if `dotnet ef` is not installed or the operation differs, follow the stop rules.

### [x] Step 3: Store the list on the server

- **Files:** in `Src/CelloManager.Core/Logic/Jobs/` `JobFinishingStore.cs`, `JobManager.cs` (modify)
- **Follow the pattern in:** `Src/CelloManager.Core/Logic/Jobs/JobRetentionStore.cs`
- **Change:**
  - Remove the `CS9113` lines in both files.
  - `JobFinishingStore.Finishing`: like `Retention` of the pattern, but a missing or unusable value gives `FinishingList.Empty`.
  - `Save`: stores with `SerializerContext.Instance.FinishingList` and logs `new EventId(16008, "JobFinishingSaved")` with the text `The list of the types of finishing was saved with {Count} entries`, only the number.
  - Reading: usable are only lists with `IsComplete()` and without `FindProblem()`. Otherwise one warning `new EventId(16009, "JobFinishingUnusable")`: `The stored types of finishing are invalid; the list is empty until a new one is saved`; after an exception `The stored types of finishing are unreadable ({ErrorType}); the list is empty until a new one is saved` with `error.GetType().Name`. Explain in a comment that the exception is not logged because its text can quote the stored entries. The resulting analyzer warning S6667 is intended.
  - `JobManager.Finishing` returns the stream of the store.
  - `JobManager.SaveFinishing`: a list without `IsComplete()` has the problem `Die Liste ist unvollständig.`; otherwise normalize it and take `FindProblem()`. With a problem call `LogRejection(problem)` and return `new ErrorMessage("Weiterverarbeitung", problem)`; without one store the normalized list and return null.
- **Do not:** pass the exception object to the logger, unlike the pattern.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 805 tests, 797 passed, 8 skipped, none failed.

### [x] Step 4: Connect server and client

- **Files:** `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/JobManagerApi.cs`, `EventsApiHelper.cs`; in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/` `IJobManagerApi.cs`, `JobManagerApi.cs`, `EventApi.cs` (all modify)
- **Change:**
  - Host `JobManagerApi`: `api.MapPut("/finishing", SaveFinishing)` behind `/retention`. The handler returns `Results<Ok, UnprocessableEntity<ErrorMessage>, ProblemHttpResult>`: without `IsComplete()` `TypedResults.Problem("The list is incomplete.", statusCode: StatusCodes.Status400BadRequest)`, otherwise like the handler `SaveRetention`.
  - `EventsApiHelper`: `SerializeC(jobManager.Finishing, SsEventNames.JobFinishing)` directly behind the line of `JobRetention`.
  - `IJobManagerApi`: `[Put("/finishing")] Task SaveFinishing([Body] FinishingList list);`
  - Client `JobManagerApi`: `Finishing` returns `events.JobFinishing`. Move the body of `SaveRetention` into `private static async Task<ErrorMessage?> SendSetting(Func<Task> save)` and use it for both settings.
  - `EventApi`: `_jobFinishing`, a `ReplaySubject<FinishingList>(1)`, filled by `ReadValue(connection.JobFinishing, _jobFinishing)` and returned `AsObservable()`, each directly behind its counterpart of `_jobRetention`.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 488 passed.

### [x] Step 5: Edit the list in the options

- **Files:** in `Src/CelloManager.UI/` `ViewModels/Jobs/JobFinishingEntryViewModel.cs`, `ViewModels/Jobs/JobFinishingViewModel.cs`, `Components/Jobs/JobFinishingPanel.razor`, `Components/Jobs/JobFinishingRow.razor` (create); `CelloManagerUI.cs`, `Pages/Options.razor` (modify)
- **Follow the pattern in:** `ViewModels/Jobs/JobRetentionViewModel.cs` and `Components/Jobs/JobRetentionPanel.razor`; for the stream of changed rows `JobEditorViewModel.ChangedParts`
- **Change:**
  - `JobFinishingEntryViewModel(string text, ErrorDispatcher errorDispatcher)`, one row:
    - `[Reactive] string? Text`, `[Reactive] bool IsDuplicate`.
    - `[ObservableAsProperty] string? Error`: `JobRules.CheckFinishing(Text)`, otherwise `Diesen Eintrag gibt es schon.` if `IsDuplicate`. An empty text is not explained.
    - `[ObservableAsProperty] string Name`, with its initial value: the trimmed text, or `Neuen Eintrag` if it is empty.
  - `JobFinishingViewModel(ErrorDispatcher errorDispatcher, IJobManager jobManager)`:
    - Reactive with private setter: `ImmutableList<JobFinishingEntryViewModel> Entries` (`[]`), `bool IsLoaded`, `string? Message`, `string? Rejection`.
    - Commands `Add` (only while loaded and below `FinishingList.MaxEntries`), `Remove`, `MoveUp`, `MoveDown` (each with the row as parameter; moving beyond an end does nothing) and `Save`. `IsFirst(entry)` and `IsLast(entry)` for the view. All commands are disposed with the view model.
    - `Save` is possible while loaded and if the normalized input has no `FindProblem()`, also for an empty list. It clears `Rejection`, writes the trimmed texts back into the existing rows, calls `SaveFinishing`, and then shows the message of a returned error as `Rejection` or sets `_loaded` and `Message` to `Die Weiterverarbeitung wurde gespeichert.` Exceptions go to `ErrorDispatcher`, and the input stays.
    - Every change of rows or texts clears `Message` and sets `IsDuplicate` of all rows: true if the trimmed text is not empty and occurs more than once without regard to case (`OrdinalIgnoreCase`).
    - Subscribe to `jobManager.Finishing` last in the constructor and through `ObserveOnUserInterface()`.
    - Dispose removed and replaced rows, and the remaining ones in `Dispose(bool disposing)`.
  - `JobFinishingRow.razor`, inherits `ReactiveComponentBase<JobFinishingEntryViewModel>`, required parameters `JobFinishingViewModel Editor` and `string Label`: a `FlareStack Row Wrap` with small gap, aligned to the start, containing
    - `FlareTextField` with `Immediate`, `AriaLabel="@Label"`, `Style="flex: 1 1 14rem; min-width: 0"`, bound to `Text` and `Error`;
    - a `FlareStack Row` without gap with three `FlareIconButton` in `CommandHelper` with the row as `CommandParameter`: `FlareIcons.ArrowUpward`, `ArrowDownward`, `Delete`; tooltips `Nach oben`, `Nach unten`, `Entfernen`; accessible names `{Name} nach oben`, `{Name} nach unten`, `{Name} entfernen`. The first row cannot be moved up, the last one not down. Needs `@using Flare.Icons`.
  - `JobFinishingPanel.razor`, in this order: title `Weiterverarbeitung`; small text `Diese Einträge stehen bei jedem Teil eines Auftrags zur Wahl. Änderungen gelten nicht für Teile, die schon gespeichert sind.`; the rows with `@key="entry"` and the label `Eintrag 1` and so on; tonal button `Eintrag hinzufügen`; `Rejection` as error alert; `Message` as success alert; filled button `Speichern`. Each button stands in a `FlareStack Row`.
  - `CelloManagerUI.Register`: `AddScoped<JobFinishingViewModel>()` behind `JobRetentionViewModel`.
  - `Options.razor`: a `FlarePaper` with `<JobFinishingPanel/>` behind the one of `JobRetentionPanel`, built the same way with `@FrameStyle`. The one of `JobRetentionPanel` changes to `@UpperFrameStyle`.
- **Critical code:** a new list replaces the input only if nothing is unsaved. `ReadInput()` returns the texts as they stand in the fields, null as an empty string and not trimmed, so that an added empty row counts as unsaved input:
  ```csharp
  private void Receive(FinishingList list)
  {
      if(_loaded is not null && ReadInput() != _loaded || list == _loaded)
      {
          return;
      }

      _loaded = list;
      // Replace Entries by new rows, dispose the previous ones, then set IsLoaded.
  }
  ```
  The stream of changes must also send for an empty list and right at the subscription: merge the texts of all rows, add `StartWith(Unit.Default)`, and call it as `Observable.Switch(...)`.
- **Do not:** replace the rows after saving, because the focus would be lost; send `Rejection` to `ErrorDispatcher` as well.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** no warning `RZ10012`; 656 tests, 20 failed: all ten of `JobFinishingFormTests`, all nine of `JobFinishingListTests` and `OpenJobsTests.RowShowsEverythingAboutThePart`. `JobFinishingPanelTests` and `UndoSettingsPanelTests` pass completely.

### [x] Step 6: Select entries in the job dialog

- **Files:** in `Src/CelloManager.UI/` `ViewModels/Jobs/JobPartEditorViewModel.cs`, `JobEditorViewModel.cs`, `JobsViewModel.cs`, `Components/Jobs/JobForm.razor`, `JobPartForm.razor`; `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/wwwroot/client.css` (all modify)
- **Change:**
  - `JobPartEditorViewModel`:
    - Reactive with private setter: `ImmutableList<string> Finishing` (`[]`, read from the part in the constructor) and `string? FinishingNote`. `Changes` also observes `Finishing`. `ToPart()` sets `Finishing = new FinishingList(Finishing)`.
    - `public void CheckFinishing(FinishingList? list)` builds `FinishingNote` from these texts in this order, separated by a space, or null without any:
      1. `Nicht mehr in der Liste: {missing entries joined by ", "}`, only if the part is not locked and the list is loaded;
      2. `Mehr als 10 Einträge sind nicht möglich.` with the number from `FinishingList.MaxSelected`, only if not locked and at least that many are selected;
      3. `Die Einträge werden in den Optionen angelegt.` if the list is loaded and empty.
    - `public void SelectFinishing(IEnumerable<string> selection, FinishingList? list)` as below.
  - `JobEditorViewModel`: new constructor parameter `IObservable<FinishingList> finishing` behind `spoolManager`; `[Reactive] FinishingList? Finishing` with private setter, null until loaded, filled through `ObserveOnUserInterface()`. Combine `ChangedParts()` with `Finishing` and call `part.CheckFinishing(list)` for every part, exactly like the existing subscription for `CheckFoil`.
  - `JobsViewModel.OpenEditor` passes `_jobManager.Finishing`.
  - `JobForm.razor` passes `Finishing="ViewModel.Finishing"` to `JobPartForm`.
  - `JobPartForm.razor`: first line `@using ColloManager.Services.Logic.Jobs`; parameter `FinishingList? Finishing`; the code below behind the field "Bogenzahl".
  - `client.css`: the rule below at the end of the file.
- **Critical code:**
  ```csharp
  ImmutableList<string> selected = [.. selection];
  if(IsLocked || selected.Count > FinishingList.MaxSelected || selected.ToHashSet(StringComparer.Ordinal).SetEquals(Finishing))
  {
      return;
  }

  ImmutableList<string> offered = list?.Entries ?? [];
  Finishing = [.. offered.Where(selected.Contains), .. selected.Where(entry => !offered.Contains(entry))];
  ```
  ```razor
  @if(Finishing is { Entries.IsEmpty: true } && ViewModel.Finishing.IsEmpty)
  {
      <FlareText>Weiterverarbeitung (freiwillig)</FlareText>
      <FlareText Typo="TypographyScale.BodySmall">@ViewModel.FinishingNote</FlareText>
  }
  else
  {
      <FlareMultiSelect TValue="string" Label="Weiterverarbeitung (freiwillig)" Chips MaxSelections="FinishingList.MaxSelected" Style="overflow-wrap: anywhere"
                        Disabled="@(ViewModel.IsLocked || Finishing is null)" Items="@(Finishing?.Entries ?? [])"
                        Values="ViewModel.Finishing" ValuesChanged="@(selection => ViewModel.SelectFinishing(selection, Finishing))" HelperText="@ViewModel.FinishingNote"/>
  }
  ```
  ```css
  /* Flare gives a field one fixed height, so the chips of a longer selection would leave it. */
  .flare-multiselect .flare-multiselect__control {
      height: auto;
      min-height: var(--_flare-input-height);
  }
  ```
- **Do not:** reorder or clean up the selection when the dialog opens or the list changes; R36 only orders it when the selection itself changes. Do not use `@bind-Values`, which would bypass the order and the lock.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 656 tests, 10 failed, all in `JobFinishingListTests` except `OpenJobsTests.RowShowsEverythingAboutThePart`. `JobFinishingFormTests` passes completely.

### [x] Step 7: Show the finishing in the job list

- **Files:** in `Src/CelloManager.UI/` `ViewModels/Jobs/JobRowModel.cs`, `Components/Jobs/JobTable.razor`, `JobCards.razor`, `JobActions.razor` (all modify)
- **Change:**
  - `JobRowModel`: `public string FinishingText`, the entries of the part joined by `", "`, behind `SidesText`.
  - `JobActions.razor`: remove the parameter `ShowMenu` and the block that uses it.
  - `JobTable.razor`:
    - Column "Folie": `gibt es nicht mehr` loses its `Style`. Below it `row.SidesText` in a `FlareText` with `Class="job-text"` and `Style="white-space: nowrap"`.
    - Column "Seiten" becomes "Weiterverarbeitung" with `row.FinishingText` in a `FlareText` with `Class="job-text"` and `Style="@EnteredStyle"`, without any text if nothing is selected.
    - Column "Bogen": the text as below; `JobActions` without `ShowMenu`.
    - New last column `<FlareColumn>` without any parameter, whose template contains only `<JobMenu ViewModel="ViewModel" Row="row"/>`.
    - `EnteredStyle`: `min-width` 4.25rem instead of 4.5rem.
  - `JobCards.razor`: directly before the line with "Bogen", only if `FinishingText` is not empty, `Weiterverarbeitung: {row.FinishingText}` in a `FlareText` with `Class="job-text"` and `Style="@EnteredStyle"`.
- **Critical code:**
  ```razor
  <FlareText Class="job-text"><span style="white-space: nowrap">@row.Sheets ·</span> <span style="white-space: nowrap">@row.Size</span></FlareText>
  ```
- **Do not:** set `Width` on a column; the table would change to equally wide columns and cut off headers.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 656 passed; no warning `RZ10012`.

### [x] Step 8: Update the documents and check everything

- **Files:** `CHANGELOG.md`, `docs/ideas.md`, `docs/features/app-layout.md` (modify)
- **Change:**
  - `CHANGELOG.md`, section `Unveröffentlicht`, `### Neu`, new bullet behind the one of "Aufträge": `Zu jedem Teil eines Auftrags lässt sich die Weiterverarbeitung angeben, also was nach dem Kaschieren damit geschieht. Welche Arbeiten zur Wahl stehen, legt eine Liste in den Optionen im Tab „Cello Manager“ fest; sie ist anfangs leer. Die Auftragsliste zeigt die gewählten Arbeiten in einer eigenen Spalte, die kaschierten Seiten stehen dort jetzt unter der Folie.`
  - `docs/ideas.md`, entry "Job planning": remove the step "Finishing" and renumber the remaining steps 1 to 4; `group of 5 steps` becomes `group of 4 steps`; `Jobs with parts exist already` becomes `Jobs with parts and their finishing exist already`. Everything else stays.
  - `docs/features/app-layout.md`, row of the options tab "Cello Manager": append `, [Weiterverarbeitung](jobs.md#weiterverarbeitung)` behind the link `Frist für Aufträge`.
- **Do not:** change `docs/features/jobs.md`; the reviewer removes its marks.
- **Run:** `dotnet build CelloManager.slnx`, then the four test commands one after the other, then `git diff bd8b8f7589b672596fff475366d20cc45f43b4dd --stat -- "Src/*Tests*"`, `git grep -n "NotImplementedException\|CS9113" -- "Src/*.cs" ":!*Tests*"` and `git grep -n "ShowMenu" -- Src`
- **Expected:** no errors; the numbers in column "After the implementation"; the three searches print nothing.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--urls "http://[::]:5391" --DatabaseDirectory=C:\Temp\cello`; this migrates its database. Check once on the first visit (server) and once after a reload (WebAssembly), through the computer name instead of `localhost`.

1. Options, tab "Cello Manager": the frame "Weiterverarbeitung" stands last, as wide as the others and with equal gaps. Add, rename, move and remove entries only with the keyboard; the focus stays usable after moving. At 360 px the buttons stand below the field, and nothing scrolls horizontally.
2. Job dialog at 1400 and 360 px, with an entry of 50 characters without spaces and a missing one: the chips wrap and stay inside the field, the note stands below it. Arrow keys, Space and Enter select; Escape closes only the drop-down.
3. List at 1280, 1400, 1600 and 1920 px, both tabs, with ten entries, an entry of 50 characters, a missing foil and 1.000.000 sheets of 120,5 × 100,5 cm: no horizontal scrolling, no header cut off, "⋮" alone at the right in the middle of every row. Cards at 960, 375 and 320 px: nothing hidden.
4. Light and dark theme: the chips and a completed part of an open job are readable.
5. Two browsers: a saved list appears in the other one and in an open job dialog; unsaved input in the options stays.
6. Remove a selected entry from the list while the dialog is open: it is named, and saving works. The list shows it without a note.
7. Afterwards neither the log of the server nor the page "Meldungen" contains an entry.

## Handover

Leave all changes uncommitted on `task/job-finishing`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because an endpoint is added, and additionally:

- completes `docs/features/jobs.md`: remove every `(approved)` mark, merge the addition into R30, and replace the superseded text (the sketches of both lists with "Seiten" as a column of its own and "Keine Weiterverarbeitung");
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Add the finishing of job parts

The options hold a list of what can happen to sheets after laminating,
and up to ten entries can be selected for each part of a job. The part
stores the texts, so later changes of the list leave existing jobs alone.
An entry that was removed in the meantime stays selected and is named in
the dialog.

The job list shows the finishing in a column of its own. The number of
sides moves below the foil, and the menu gets its own column, so that it
no longer slips below the other buttons.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [x] R31, R34, R35, R30 addition, older jobs and unusable list on the server: Services and Core tests pass unchanged (steps 1 to 3)
- [x] R32, R33 through HTTP and events: `JobApiTests` and `EventReconnectTests` pass unchanged (step 4)
- [x] R31 to R33 in the options: `JobFinishingPanelTests` and `UndoSettingsPanelTests` pass unchanged (step 5)
- [x] R34, R36, R37 in the dialog: `JobFinishingFormTests` pass unchanged (step 6)
- [x] R37 to R39 in the list: `JobFinishingListTests` and `OpenJobsTests` pass unchanged (step 7)
- [x] R40: no calculation and no booking added (diff review)
- [x] Existing migrations unchanged, model and migration match (step 2)
- [x] No stub left, no `RZ10012` (steps 7 and 8)
- [x] Changelog, ideas and app layout updated, specification left to the reviewer (step 8)
- [x] UI checks reported as open
