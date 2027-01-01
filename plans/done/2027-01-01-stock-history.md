# Stock history and stock corrections

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because the EF migration, the transactions and the loading loop, which would otherwise need Opus, are given as code that was compiled and run against all acceptance tests; the rest follows patterns in the repository.
- **Goal:** Every change of the stock is recorded with its time and kind and can be read in a new tab of the editor. Counted amounts are booked as corrections on a page of their own, an unused spool is returned on the foil card, and the options set how long an opposite click takes a booking back.
- **Specification:** [docs/features/stock-history.md](../../docs/features/stock-history.md) R1 to R25 and all error cases; the requirements marked `(approved)` in [foil-viewer.md](../../docs/features/foil-viewer.md) (R9, R10), [data-transfer.md](../../docs/features/data-transfer.md) (R1) and [app-layout.md](../../docs/features/app-layout.md) (R10)

## Acceptance criteria

`Contract`, `Record`, `Undo`, `Rename`, `Correct`, `Query`, `Setting`, `Migration`, `Api`, `Events`, `Card`, `Count`, `Panel`, `History` and `Zone` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R1 | Every change of the stock creates exactly one movement with time, foil, kind, signed actual amount and the stock afterwards | Record, all tests; Correct `ResultStaysWithinTheLimits` |
| R2 | Stock and movement are stored together or not at all | Record `FailedMovementLeavesTheStockUnchanged`, `FailedStockLeavesTheHistoryUnchanged`; Rename `FailedRename...`; Correct `FailureOfOneCorrectionPreventsAll` |
| R3 | Kinds and groups as in the table of the specification | Contract `EveryKindHasAStoredNumberAndAGroup`; Record; History `EveryKindHasItsName` |
| R4 | An opposite click takes back the latest booking that is not older than the set time and not taken back yet; "+" only while the consumption is above 0; also after a restart | Undo, all tests on reversals |
| R5 | Consumption is withdrawals less their reversals and returns, never below 0; nothing else counts | Undo `OnlyWithdrawals...`, `ParallelReturns...`, `ReturnedWithdrawal...` |
| R6 | No movement without a change, except begin and end of a foil | Record `BeginAndEnd...`, `EditorRecords...`, `ImportRecords...` |
| R7 | The history follows a rename, outlives the deletion and continues with a new creation | Rename, all tests |
| R8 | One "Anfangsbestand" per existing foil with the update; then the sum of all movements is the stock | Migration, all tests; `AssertSums` in most Core tests |
| R9 | No way to change or delete movements | No such member in `IStockHistoryManager` and no such endpoint (diff review) |
| R10; foil-viewer R9 | "Bestand korrigieren" beside the other two buttons, not in the menu; the way back is always there | Card `PageLeadsToTheCorrection`; Count `WithoutFoils...`; UI check 1 |
| R11 to R13, R15, R16 | Sorting, empty fields, limits, difference, sums, common booking, question before leaving | Count, tests of the same content; Correct `FailureOfOne...`, `MissingFoil...` |
| R14 | The difference to the stock shown at the input is booked, and the row names a changed result | Count `LaterBookings...`, `NewInput...`, `ShownResult...`; Correct `OnlyTheDifference...`, `CorrectionAndParallel...` |
| R17 | Pages of 50; time of the browser with the year | History `OlderMovements...`, `NewestMovement...`; Query `Pages...`, `ExactlyOnePage...`; Zone |
| R18, R19 | Searchable foil filter with deleted foils marked, group filter, both on the whole history | History `BothFilters...`, `FilterOffers...`; Query `FiltersWorkTogether...`; search: UI check 5 |
| R20 | New movements appear; filter and loaded rows stay, nothing is lost or doubled | History `NewMovements...`, `MovementDuringLoading...`, `LateAnswer...`, `FilterSurvives...`; Query `Refresh...`, `EveryMovement...`; Api `MovementsAndSettings...`; Events |
| R21 to R23; app-layout R10 | Time from 0 to 60, default 5, 0 switches it off; frame between the other two; only "Speichern" applies it; unsaved input stays | Panel; Setting; Undo `ChangedTime...`; Contract `UndoTime...`; Api |
| R24, R25; foil-viewer R10 | "Rückgabe" on each card books one spool; locked without consumption, from 1000 on and during a booking; follows other browsers; checked on the server | Card; Undo `Return...`, `ParallelReturns...` |
| data-transfer R1 | "Verlauf" is the fourth tab; unsaved input survives a change of the tab | History `HistoryIsTheFourthTab`; existing `ShowsFoilAndPriceAreas` |
| Error cases | Every row of the table in the specification | Record (failed movement, interrupted import, re-creation by a delivery); Undo (too late, return by mistake, before the recording, last return, clock); Rename (amount and name together, name of a deleted foil); Correct and Count (limits, deleted or renamed foil, deletion while booking, unreachable server, no foils, `InputIsLost...`); Setting and Panel (unusable value, failed saving). Snackbar for a failed "Rückgabe": Card `FailedReturn...` |

## Scope

Paths are relative to `Src`. `Services` is `ColloManager.Services`, `Core` is `CelloManager.Core`, `Data` is `CelloManager.Data`, `UI` is `CelloManager.UI`, `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** `Services/Logic/Foil/StockHistory/StockMovementKinds.cs`, `.../UndoSettings.cs`, `Services/Logic/Foil/SpoolManager/StockCorrection.cs`, `Core/Logic/Foil/StockHistoryManager.cs`, `Core/Logic/Foil/SpoolManager.cs` (`RunReturn`, `CorrectStock`), `Client/Core/StockHistoryManagerApi.cs`, `Client/Core/SpoolManagerApi.cs`, `UI/BrowserTimeZone.cs`, `UI/Pages/Correction.razor`
- **Modify:** `Services/SerializerContext.cs`, `Services/Logic/Foil/SpoolManager/ReadySpoolModel.cs`; `Data/SpoolDataBase.cs`, `Data/DataOperationManager.cs`, `Data/Migrations/SpoolDataBaseModelSnapshot.cs` (by the tool); `Core/Data/SpoolRepository.cs`, `Core/Data/Converter/Mapper.cs`; `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`, `Host/Services/SpoolManagerApi.cs`; `Client/Core/` `ClientCoreConfig.cs`, `EventApi.cs`, `IEventApi.cs`, `IEventApiConnection.cs`, `ISpoolManagerApi.cs`; `UI/CelloManagerUI.cs`, `UI/Components/Foil/FoilCard.razor`, `UI/Pages/` `FoilEditor.razor`, `FoilsViewer.razor`, `Options.razor`, `UI/ViewModels/Foil/` `FoilViewModel.cs`, `FoilsViewerViewModel.cs`; `AGENTS.md`, `CHANGELOG.md`, `docs/service-specification.md`, `docs/ideas.md`
- **Create:** `Data/StockMovementDb.cs`, `Data/Migrations/<timestamp>_AddStockMovements.cs` with its designer file; `Core/Data/StockLedger.cs`; `Host/Services/StockHistoryManagerApi.cs`; `UI/wwwroot/browserTime.js`, `UI/Pages/Correction.razor.cs`; `UI/Components/Foil/` `StockCorrectionRow.razor`, `UndoSettingsPanel.razor`, `StockHistoryPanel.razor`; `UI/ViewModels/Foil/` `StockCorrectionRowViewModel.cs`, `StockCorrectionCategory.cs`, `StockCorrectionViewModel.cs`, `UndoSettingsViewModel.cs`, `StockHistoryViewModel.cs`, `StockHistoryFoilOption.cs`, `StockMovementModel.cs`
- **Already complete in the commit of the tests:** the other types in `Services/Logic/Foil/StockHistory`, `ISpoolManager`, `SsEventNames`, `IStockHistoryManagerApi`, `IBrowserTimeZone`, the registration in `LogicModule`, the constructor parameters of `SpoolManager` and `SpoolRepository`, and the parameter `kind` of `ChangeSpool`, which is not used yet.
- **Unchanged:** existing migrations and tables, packages, `OrderManager`, `DatabaseBackup`, `README.md` (it does not describe bookings), `docs/features/*`.
- **Out of scope:** everything under "Abgrenzung" in the specification.

## Decisions, facts and assumptions

- **One table, one writer.** All movements are in `StockMovements`. Only `SpoolRepository` writes them, inside its mutation gate and in the work item that changes the stock. `DataOperationManager` saves a work item as one unit. The caches change afterwards: `_spools` first, then the ledger.
- **All writers of the amount** are `ChangeSpool` (editor, import, creation, rename), `BookSingle` (−, +, return), `CorrectStock`, `Delete`, `CompleteOrder` and the repository's `UpdateSpool`. A search for `Spools` in `Core` found no others.
- **Order** is `Number`, an autoincrement key that is never reused. The clock is only displayed.
- **Clock set back:** the age of a booking is the absolute difference to now. A small adjustment still allows a reversal, a large one does not keep an old booking reversible.
- **Initial stock:** the migration inserts it itself. EF runs each migration in one transaction together with its history entry, so it exists exactly once, also after an interrupted start. Ids are copied, so foils that differ only by case or category stay separate.
- **Interrupted start:** EF Core waits forever for a lock that a killed process leaves in `__EFMigrationsLock`. This was reproduced. Only one server uses the database, so the lock is removed before migrating.
- **Live history:** the stream `Foils` holds one small entry per foil (name, consumption, number of the latest movement). Every movement and rename changes it, which is the signal to read again. The movements themselves are read from the database page by page and never cached.
- **Rename** uses `ExecuteUpdateAsync`, which runs at once and not with `SaveChanges`. It therefore needs an explicit transaction.
- **View models outlive their page**, because they are scoped. The correction page starts anew with `Start()`, the history follows new movements only between `Open()` and its disposal.
- With 300,000 movements the totals at the start took about 75 ms and a page less than 10 ms in plain SQLite.
- A numeric field of Flare with `int?` discards characters that do not form a whole number, so the visible value is always the value of the view model. Checked in the browser; no code needed.
- **Assumptions (details not in the specification):** the foil filter returns to "Alle" if its foil gets a new name; the filters start empty each time the page is opened; an invalid amount is not counted as "gezählt"; "Rückgabe" is also locked while "−" or "+" of the same card is running; the table of the correction page has a fourth heading, "Abweichung"; leaving the page through the menu, the address or a reload never asks. If an older program version books into the updated database, the sums no longer match the stock, and nothing repairs that; the automatic update avoids it, because a rollback also restores the database.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases. `dotnet ef` uses the design-time factory `Src/CelloManager.Data/Design/DatabaseBuilder.cs` with `:memory:`; run only the two `dotnet ef` commands of step 2, never `database update`.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, no threads, `ConfigureAwait(true)` in view models, no local time of the server.
- `GET` endpoints never change state.
- MVVM: checks and derived values in the view model, commands through `CommandHelper`.
- Flare parameters: use only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/stock-history`; **base branch:** `develop`
- **Commit:** `d29c7063ed61e14e13ff752feb6d2ef5c2a3a9b4`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/StockHistoryContractTests.cs` (Contract)
  - `Src/CelloManager.Core.Tests/StockHistory/`: `StockRecordingTests.cs` (Record), `StockUndoTests.cs` (Undo), `StockHistoryRenameTests.cs` (Rename), `StockCorrectionTests.cs` (Correct), `StockHistoryQueryTests.cs` (Query), `UndoSettingsTests.cs` (Setting), `StockHistoryMigrationTests.cs` (Migration), `StockHistoryFixture.cs`; `FixedStockHistory.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `StockHistoryApiTests.cs` (Api), `EventReconnectTests.cs` (Events)
  - `Src/CelloManager.UI.Tests/`: `FoilReturnTests.cs` (Card), `StockCorrectionPageTests.cs` (Count), `UndoSettingsPanelTests.cs` (Panel), `StockHistoryPanelTests.cs` (History), `BrowserTimeZoneTests.cs` (Zone), the fakes and test contexts
- **Command:** `dotnet test --project <project>`

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 205 passed | 227, 22 failed | `NotImplementedException`; types not registered | 227 passed |
| `Src/CelloManager.Core.Tests` | 526, 520 passed, 6 skipped | 593, 67 failed, 6 skipped | `NotImplementedException`; table `StockMovements` missing | 587 passed, 6 skipped |
| `Src/CelloManager.UI.Tests` | 376 passed | 438, 63 failed | `NotImplementedException`; button, frame and tab not found | 438 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 292 passed | 306, 16 failed | 404 instead of the expected status, proxy not registered, events missing | 306 passed |

- Three tests that existed before now fail on purpose: `FoilEditorTests.ShowsFoilAndPriceAreas` expects the fourth tab; `Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce` expect two more streams.
- No new test already passes.
- The planner made all tests pass with a trial implementation in a temporary worktree, which has been removed. The 6 skipped tests need Linux and were skipped before as well.

## Preflight

1. `git branch --show-current` prints `task/stock-history`.
2. `git status --short` prints nothing.
3. `git diff d29c7063ed61e14e13ff752feb6d2ef5c2a3a9b4 -- Src` prints nothing.
4. The four test commands give the numbers in column "Now".

## Steps

### [x] Step 1: Complete the contracts

- **Files:** `Services/Logic/Foil/StockHistory/StockMovementKinds.cs`, `.../UndoSettings.cs`, `Services/Logic/Foil/SpoolManager/StockCorrection.cs`, `.../ReadySpoolModel.cs`, `Services/SerializerContext.cs` (modify)
- **Change:**
  - `GetGroup`: withdrawal, reversed withdrawal and return are `Consumption`; receipt, reversed receipt and delivery are `Receipts`; everything else is `Corrections`. `GetKinds` filters all enum values with `GetGroup`.
  - `UndoSettings.FindProblem`: null from 0 to `MaxMinutes`, otherwise `Der Wert muss zwischen 0 und 60 liegen.` with the limit from the constant.
  - `StockCorrection.Apply` and `AreValid` as in the critical code.
  - `ReadySpoolModel.RunReturn()` like `RunIncrement()`.
  - `SerializerContext`: register `UndoSettings`, `StockMovementPage`, `ImmutableList<StockCorrection>` and `Change<StockHistoryFoil, EntityId>[]`.
- **Critical code** in `StockCorrection`:
  ```csharp
  /// <summary>Returns the stock after the correction within the allowed limits.</summary>
  public static int Apply(int current, int counted, int shown) => Math.Clamp(current + counted - shown, 0, MaxAmount);

  public static bool AreValid([NotNullWhen(true)] IReadOnlyCollection<StockCorrection?>? corrections)
      => corrections is { Count: > 0 }
      && corrections.All(IsValid)
      && corrections.Select(correction => correction!.Id).Distinct().Count() == corrections.Count;

  // Missing JSON properties leave the value objects uninitialized.
  private static bool IsValid(StockCorrection? correction)
      => correction is not null
      && correction.Id.IsInitialized()
      && correction.Shown.IsInitialized()
      && correction.Counted.IsInitialized()
      && correction.Counted.Value is >= 0 and <= MaxAmount;
  ```
- **Do not:** require a valid `Shown` beyond being initialized; an old entry can have the stock `NotSet` (-1).
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests`
- **Expected:** 227 passed.

### [x] Step 2: Create the table with the initial stock

- **Files:** `Data/StockMovementDb.cs`, the migration (create), `Data/SpoolDataBase.cs`, `Data/DataOperationManager.cs` (modify)
- **Read first:** `Src/CelloManager.Data/Migrations/20261210203554_AddOptions.cs`, `DataOperationManager.cs`
- **Change:**
  - Entity as in the critical code; `DbSet<StockMovementDb> StockMovements` in `SpoolDataBase` like the other sets.
  - In the folder `Src/CelloManager.Data` run `dotnet restore` and `dotnet ef migrations add AddStockMovements`. Give the class the name pattern and the two `#pragma` pairs of `AddOptions` (also in the designer file). `Up` must only create the table `StockMovements` with the annotation `Sqlite:Autoincrement` on `Number`, the unique index on `Reverses` and the index on `SpoolId`. Append the SQL below at the end of `Up`.
  - `DataOperationManager`: call `RemoveStaleMigrationLock` directly before `MigrateAsync`.
- **Critical code**, entity:
  ```csharp
  /// <summary>One change of the stock. The entries belong to the foil with the id, even after it was deleted.</summary>
  [Index(nameof(SpoolId))]
  [Index(nameof(Reverses), IsUnique = true)]
  public sealed class StockMovementDb
  {
      /// <summary>Assigned by the database in the order of the bookings and never used twice.</summary>
      [Key]
      public long Number { get; init; }

      public DateTimeOffset Time { get; init; }

      [MaxLength(36)]
      public string SpoolId { get; init; } = string.Empty;

      [MaxLength(100)]
      public string Name { get; init; } = string.Empty;

      [MaxLength(100)]
      public string Category { get; init; } = string.Empty;

      public int Kind { get; init; }

      public int Amount { get; init; }

      /// <summary>The stock after the change.</summary>
      public int Stock { get; init; }

      /// <summary>The number of the booking that this one takes back. A booking can be taken back only once.</summary>
      public long? Reverses { get; init; }
  }
  ```
  End of `Up`:
  ```csharp
  // Every existing foil starts its history with its current stock (kind 9 = InitialStock). Being part of the
  // migration, this happens exactly once and together with the creation of the table.
  migrationBuilder.Sql(
      """
      INSERT INTO "StockMovements" ("Time", "SpoolId", "Name", "Category", "Kind", "Amount", "Stock", "Reverses")
      SELECT strftime('%Y-%m-%d %H:%M:%f+00:00', 'now'), "Id", "Name", "Category", 9, "Amount", "Amount", NULL
      FROM "Spools"
      ORDER BY "Category", "Name", "Id";
      """);
  ```
  `DataOperationManager`:
  ```csharp
  // EF Core waits forever for a lock that a killed process has left behind. Only one server uses the database, and each
  // migration is a transaction of its own, so an existing lock protects nothing.
  private async Task RemoveStaleMigrationLock(SpoolDataBase dataBase)
  {
      // The check must not create a missing database file, because MigrateAsync also configures a new one.
      if(!await dataBase.Database.CanConnectAsync().ConfigureAwait(false)
      || await dataBase.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS \"Value\" FROM sqlite_master WHERE name = '__EFMigrationsLock'").SingleAsync().ConfigureAwait(false) == 0)
      {
          return;
      }

      if(await dataBase.Database.ExecuteSqlRawAsync("DELETE FROM \"__EFMigrationsLock\"").ConfigureAwait(false) > 0)
      {
          _logger.LogWarning(new EventId(1013, "MigrationLockRemoved"), "The lock of an interrupted database migration was removed");
      }
  }
  ```
- **Do not:** create the initial stock at the start of the program instead, because an interruption would then leave it missing or doubled. Do not use the enum in the migration; a released migration must not change with the code. Do not edit another migration.
- **Run:** `dotnet ef migrations has-pending-model-changes` in `Src/CelloManager.Data`, then `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** no changes since the last migration; the same 67 tests fail as before.

### [x] Step 3: Record movements in the repository

- **Files:** `Core/Data/StockLedger.cs` (create), `Core/Data/SpoolRepository.cs`, `Core/Data/Converter/Mapper.cs` (modify)
- **Read first:** `SpoolRepository.cs` completely, `Data/DatabaseWorkitem.cs`
- **Mapper:** `public static partial StockMovement FromDatabase(this StockMovementDb data);` with `[MapperIgnoreSource(nameof(StockMovementDb.Reverses))]`.
- **`StockLedger(DataOperationManager manager, TimeProvider timeProvider)`**, `[Disposable] public sealed partial class`, with a `SourceCache<StockHistoryFoil, EntityId> _foils` marked `[Dispose]`:

  | Member | Behavior |
  | --- | --- |
  | `IObservable<...> Foils` | `_foils.Connect().ObserveOn(Scheduler.Default)` |
  | `Task<StockMovementPage> GetMovements(StockMovementQuery)` | Critical code |
  | `internal Task Init(Func<EntityId, bool> exists)` | Critical code |
  | `internal int GetConsumption(EntityId)` | Consumption from `_foils`, 0 if missing |
  | `internal StockMovementDb CreateMovement(SpoolData changed, StockMovementKind kind, int amount, long? reverses = null)` | `Time` from `timeProvider.GetUtcNow()`, `Stock` from `changed.Amount`, id as string |
  | `internal Task<long?> FindReversible(...)`, `internal static Task Rename(...)`, `internal void Publish(...)` | Critical code |
  | `private static string IdToString(EntityId)` | `id.Value.ToString("D", CultureInfo.InvariantCulture)` |

  ```csharp
  /// <summary>Reads the movements from the database, because the unlimited history is not kept in memory.</summary>
  public async Task<StockMovementPage> GetMovements(StockMovementQuery query)
  {
      List<StockMovementDb> rows = [];
      var hasOlder = false;
      DatabaseWorkitem workItem = new(
          async db =>
          {
              IQueryable<StockMovementDb> movements = Filter(db.StockMovements.AsNoTracking(), query).OrderByDescending(movement => movement.Number);
              if(query.From is { } from)
              {
                  rows = await movements.Where(movement => movement.Number >= from).ToListAsync().ConfigureAwait(false);
                  hasOlder = await movements.AnyAsync(movement => movement.Number < from).ConfigureAwait(false);
                  return;
              }

              rows = await movements.Take(StockMovementQuery.PageSize + 1).ToListAsync().ConfigureAwait(false);
              hasOlder = rows.Count > StockMovementQuery.PageSize;
          },
          _ => { });
      await manager.RunItem(workItem).ConfigureAwait(false);

      IEnumerable<StockMovementDb> page = query.From is null ? rows.Take(StockMovementQuery.PageSize) : rows;
      return new StockMovementPage([.. page.Select(movement => movement.FromDatabase())], hasOlder);
  }

  /// <summary>Reads the totals of all foils. Must run after the spools were loaded.</summary>
  internal async Task Init(Func<EntityId, bool> exists)
  {
      int[] consumption = GetNumbers(StockMovementGroup.Consumption);
      var totals = await manager.Query(
                                     db => db.StockMovements,
                                     movements => movements.GroupBy(movement => movement.SpoolId)
                                                           .Select(group => new
                                                                            {
                                                                                Last = group.Max(movement => movement.Number),
                                                                                Consumption = -group.Sum(movement => consumption.Contains(movement.Kind) ? movement.Amount : 0),
                                                                            }))
                                .ConfigureAwait(false);
      Dictionary<long, int> consumptions = totals.ToDictionary(total => total.Last, total => total.Consumption);

      // The latest movement of a foil has its current name; a rename changes all of them.
      IEnumerable<StockMovementDb> latest = await manager.Query(
                                                              db => db.StockMovements,
                                                              movements => movements.Where(movement => movements.GroupBy(other => other.SpoolId)
                                                                                                                .Select(group => group.Max(other => other.Number))
                                                                                                                .Contains(movement.Number)))
                                                         .ConfigureAwait(false);

      _foils.AddOrUpdate(latest.Select(row => row.FromDatabase())
                               .Select(movement => new StockHistoryFoil(movement.SpoolId, movement.Name, movement.Category, !exists(movement.SpoolId), consumptions[movement.Number], movement.Number)));
  }

  /// <summary>Returns the number of the latest booking of this kind that is not taken back yet, if it is recent enough.</summary>
  internal async Task<long?> FindReversible(SpoolDataBase db, EntityId spool, StockMovementKind kind, TimeSpan window)
  {
      if(window <= TimeSpan.Zero)
      {
          return null;
      }

      string id = IdToString(spool);
      StockMovementDb? latest = await db.StockMovements.AsNoTracking()
                                        .Where(movement => movement.SpoolId == id && movement.Kind == (int)kind)
                                        .Where(movement => !db.StockMovements.Any(other => other.Reverses == movement.Number))
                                        .OrderByDescending(movement => movement.Number)
                                        .FirstOrDefaultAsync()
                                        .ConfigureAwait(false);

      // After the clock was set back, a booking seems to lie in the future; its real age is unknown then.
      return latest is not null && (timeProvider.GetUtcNow() - latest.Time).Duration() <= window ? latest.Number : null;
  }

  /// <summary>Gives all movements of the foil the new name. Needs a transaction of the caller, because it is executed immediately.</summary>
  internal static Task Rename(SpoolDataBase db, EntityId oldId, SpoolData renamed)
  {
      string id = IdToString(oldId);
      string newId = IdToString(renamed.Id);
      string name = renamed.Name.Value;
      string category = renamed.Category.Value;

      // The movements of an earlier foil with the new name already have exactly this name, because the id depends on it.
      return db.StockMovements.Where(movement => movement.SpoolId == id)
               .ExecuteUpdateAsync(update => update.SetProperty(movement => movement.SpoolId, newId)
                                                   .SetProperty(movement => movement.Name, name)
                                                   .SetProperty(movement => movement.Category, category));
  }

  /// <summary>Takes over a rename and stored movements. Must be called after the work item has succeeded.</summary>
  internal void Publish(IEnumerable<StockMovementDb> stored, EntityId? oldId = null, SpoolData? renamed = null)
      => _foils.Edit(update =>
                     {
                         if(oldId is { } old && renamed is not null)
                         {
                             Merge(update, old, renamed);
                         }

                         foreach (StockMovement movement in stored.Select(row => row.FromDatabase()))
                         {
                             Optional<StockHistoryFoil> foil = update.Lookup(movement.SpoolId);
                             int consumption = foil.HasValue ? foil.Value.Consumption : 0;
                             int consumed = movement.Kind.GetGroup() == StockMovementGroup.Consumption ? -movement.Amount : 0;
                             update.AddOrUpdate(new StockHistoryFoil(movement.SpoolId, movement.Name, movement.Category, movement.Kind == StockMovementKind.Deletion, consumption + consumed, movement.Number));
                         }
                     });

  private static void Merge(ISourceUpdater<StockHistoryFoil, EntityId> update, EntityId oldId, SpoolData renamed)
  {
      Optional<StockHistoryFoil> moved = update.Lookup(oldId);
      if(!moved.HasValue)
      {
          return;
      }

      Optional<StockHistoryFoil> earlier = update.Lookup(renamed.Id);
      update.RemoveKey(oldId);
      update.AddOrUpdate(new StockHistoryFoil(
                             renamed.Id,
                             renamed.Name,
                             renamed.Category,
                             IsDeleted: false,
                             moved.Value.Consumption + (earlier.HasValue ? earlier.Value.Consumption : 0),
                             Math.Max(moved.Value.LastMovement, earlier.HasValue ? earlier.Value.LastMovement : 0)));
  }

  private static IQueryable<StockMovementDb> Filter(IQueryable<StockMovementDb> movements, StockMovementQuery query)
  {
      if(query.Foil is { } foil)
      {
          string id = IdToString(foil);
          movements = movements.Where(movement => movement.SpoolId == id);
      }

      if(query.Group is { } group)
      {
          int[] kinds = GetNumbers(group);
          movements = movements.Where(movement => kinds.Contains(movement.Kind));
      }

      return query.Before is { } before ? movements.Where(movement => movement.Number < before) : movements;
  }

  private static int[] GetNumbers(StockMovementGroup group) => [.. group.GetKinds().Select(kind => (int)kind)];
  ```
- **`SpoolRepository`:**
  - Field `[Dispose] private readonly StockLedger _ledger = new(manager, timeProvider ?? TimeProvider.System);` and property `Ledger`. Remove `_spoolOperator`. `Init` calls `_ledger.Init(id => _spools.Lookup(id).HasValue)` after the caches are filled.
  - `ChangeSpool`: creates the movements with `CreateMovements(current, changed, kind)`, then calls `Rename(id, current, changed, movements)` or `Store([changed], movements)`. Add to its remarks: the kind applies to a changed amount and to a new spool, except that a correction creates an initial stock.
  - `UpdateSpool(data)` becomes a call of `ChangeSpool(data.Id, StockMovementKind.Correction, _ => data)`.
  - `Delete`: false without a stored spool. Otherwise one work item removes the spool and adds a movement of the kind `Deletion` with the negative stock as amount and stock 0; then remove the spool from the cache and publish the movement.
  - New public `BookSingle` and `CorrectStock`, and the private helpers below.
  - `Rename` and `SaveWithHistory` as below; its computation of `changedOrders` and the updates of `_spools` and `_orders` stay, followed by `_ledger.Publish(movements, old.HasValue ? oldId : null, renamed)`.
  - `CompleteOrder`: pass a `List<StockMovementDb> movements` to `ApplyCompletion` (no longer static), add it to `db.StockMovements` in the same work item, and publish it after both caches. `ApplyCompletion` adds `CreateMovements(previousSpool, updatedSpool, StockMovementKind.Delivery)` for a stored spool and `CreateMovements(Optional.None<SpoolData>(), newSpool, StockMovementKind.Delivery)` for a new one. Move its summing of the ordered amounts unchanged into `SumAmounts(PendingOrderDb order)`, so that it stays under 40 lines.
- **Critical code** in `SpoolRepository`:
  ```csharp
  /// <summary>Withdraws, adds or returns one spool, or takes the latest opposite booking back. Does nothing if the stock does not allow it.</summary>
  public async Task<bool> BookSingle(EntityId id, StockMovementKind kind, TimeSpan undoWindow)
  {
      await _mutationGate.WaitAsync().ConfigureAwait(false);
      try
      {
          Optional<SpoolData> current = _spools.Lookup(id);
          if(!current.HasValue || !CanBook(current.Value, kind))
          {
              return false;
          }

          int amount = kind == StockMovementKind.Withdrawal ? -1 : 1;
          SpoolData changed = current.Value with { Amount = current.Value.Amount + amount };
          StockMovementDb? movement = null;
          DatabaseWorkitem workItem = new(
              async db =>
              {
                  movement = await CreateSingle(db, changed, kind, amount, undoWindow).ConfigureAwait(false);
                  db.Spools.Update(changed.ToDatabase());
                  db.StockMovements.Add(movement);
              },
              errorDispatcher.Send);
          await manager.RunItem(workItem).ConfigureAwait(false);

          _spools.AddOrUpdate(changed);
          _ledger.Publish([movement!]);
          return true;
      }
      finally
      {
          _mutationGate.Release();
      }
  }

  /// <summary>Books all corrections in one transaction. Returns false and books nothing if a spool does not exist.</summary>
  public async Task<bool> CorrectStock(IReadOnlyCollection<StockCorrection> corrections)
  {
      await _mutationGate.WaitAsync().ConfigureAwait(false);
      try
      {
          if(corrections.Any(correction => !_spools.Lookup(correction.Id).HasValue))
          {
              return false;
          }

          (SpoolData Changed, StockMovementDb[] Movements)[] changes =
          [
              .. corrections.Select(correction => Correct(_spools.Lookup(correction.Id).Value, correction))
                            .Where(change => change.Movements.Length > 0),
          ];
          if(changes.Length > 0)
          {
              await Store([.. changes.Select(change => change.Changed)], [.. changes.SelectMany(change => change.Movements)]).ConfigureAwait(false);
          }

          return true;
      }
      finally
      {
          _mutationGate.Release();
      }
  }

  private (SpoolData Changed, StockMovementDb[] Movements) Correct(SpoolData current, StockCorrection correction)
  {
      SpoolData changed = current with { Amount = StockCorrection.Apply(current.Amount.Value, correction.Counted.Value, correction.Shown.Value) };
      return (changed, CreateMovements(current, changed, StockMovementKind.Correction));
  }

  private bool CanBook(SpoolData spool, StockMovementKind kind)
      => kind switch
      {
          StockMovementKind.Withdrawal => spool.Amount.CanDecrement,
          StockMovementKind.Receipt => spool.Amount.CanIncrement,
          StockMovementKind.Return => spool.Amount.CanIncrement && _ledger.GetConsumption(spool.Id) > 0,
          _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only single spools can be booked."),
      };

  private async Task<StockMovementDb> CreateSingle(SpoolDataBase db, SpoolData changed, StockMovementKind kind, int amount, TimeSpan undoWindow)
  {
      // Returns have already used up the withdrawals if nothing is consumed; taking one back would make the consumption negative.
      (StockMovementKind Opposite, StockMovementKind Reversal)? undo = kind switch
      {
          StockMovementKind.Withdrawal => (StockMovementKind.Receipt, StockMovementKind.ReversedReceipt),
          StockMovementKind.Receipt when _ledger.GetConsumption(changed.Id) > 0 => (StockMovementKind.Withdrawal, StockMovementKind.ReversedWithdrawal),
          _ => null,
      };

      return undo is { } found && await _ledger.FindReversible(db, changed.Id, found.Opposite, undoWindow).ConfigureAwait(false) is { } reverses
          ? _ledger.CreateMovement(changed, found.Reversal, amount, reverses)
          : _ledger.CreateMovement(changed, kind, amount);
  }

  // Empty if the amount of an existing spool stays the same. A new spool is recorded even without stock.
  private StockMovementDb[] CreateMovements(Optional<SpoolData> current, SpoolData changed, StockMovementKind kind)
  {
      if(!current.HasValue)
      {
          return [_ledger.CreateMovement(changed, kind == StockMovementKind.Correction ? StockMovementKind.InitialStock : kind, changed.Amount.Value)];
      }

      int amount = changed.Amount.Value - current.Value.Amount.Value;
      return amount == 0 ? [] : [_ledger.CreateMovement(changed, kind, amount)];
  }

  // Must be called inside the mutation gate.
  private async Task Store(IReadOnlyCollection<SpoolData> changedSpools, IReadOnlyCollection<StockMovementDb> movements)
  {
      ILookup<bool, SpoolDataDb> spools = changedSpools.ToLookup(spool => _spools.Lookup(spool.Id).HasValue, spool => spool.ToDatabase());
      DatabaseWorkitem workItem = new(
          db =>
          {
              db.Spools.UpdateRange(spools[true]);
              db.Spools.AddRange(spools[false]);
              db.StockMovements.AddRange(movements);
              return Task.CompletedTask;
          },
          errorDispatcher.Send);
      await manager.RunItem(workItem).ConfigureAwait(false);

      _spools.AddOrUpdate(changedSpools);
      _ledger.Publish(movements);
  }
  ```
  The work item of `Rename`:
  ```csharp
  async db =>
  {
      db.Spools.Add(renamed.ToDatabase());
      db.Orders.UpdateRange(changedOrders.Select(order => order.ToDatabase()));
      db.StockMovements.AddRange(movements);
      if(old.HasValue)
      {
          db.Spools.Remove(old.Value.ToDatabase());
          await SaveWithHistory(db, oldId, renamed).ConfigureAwait(false);
      }
  },
  errorDispatcher.Send);

  // The history is renamed by a statement of its own and not by SaveChanges, so both need a common transaction.
  private static async Task SaveWithHistory(SpoolDataBase db, EntityId oldId, SpoolData renamed)
  {
      IDbContextTransaction transaction = await db.Database.BeginTransactionAsync().ConfigureAwait(false);
      await using (transaction.ConfigureAwait(false))
      {
          await StockLedger.Rename(db, oldId, renamed).ConfigureAwait(false);
          await db.SaveChangesAsync().ConfigureAwait(false);
          await transaction.CommitAsync().ConfigureAwait(false);
      }
  }
  ```
  The stored spool in `ApplyCompletion`:
  ```csharp
  // Read before the entity changes, because the movement needs the previous amount.
  SpoolData previousSpool = storedSpool.FromDatabase();
  SpoolData updatedSpool = previousSpool with { Amount = storedSpool.Amount + amount };
  db.Entry(storedSpool).CurrentValues.SetValues(updatedSpool.ToDatabase());
  changedSpools.Add(updatedSpool);
  movements.AddRange(CreateMovements(previousSpool, updatedSpool, StockMovementKind.Delivery));
  ```
- **Do not:** compute the delivered difference after `SetValues`, where it is always 0. Do not decide about a reversal or a return outside the gate. Do not publish before the work item has succeeded.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** builds; still exactly the 67 acceptance tests fail, because the managers are stubs.

### [x] Step 4: Implement the managers

- **Files:** `Core/Logic/Foil/StockHistoryManager.cs`, `Core/Logic/Foil/SpoolManager.cs` (modify)
- **Read first:** `Core/Logic/Foil/OrderLevelManager.cs`
- **`StockHistoryManager`:** follows `OrderLevelManager`.
  - `public const string OptionKey = "UndoSettings"`; `Foils` and `GetMovements` come from `repository.Ledger`.
  - `SaveSettings`: a problem is logged as debug with `new EventId(11001, "UndoSettingsRejected")` and returned as `new ErrorMessage("Rücknahme von Buchungen", problem)`. Otherwise store with `SerializerContext.Instance.UndoSettings`, log `new EventId(11000, "UndoSettingsSaved")` as information with the minutes, return null.
  - `Settings`: as in the pattern, with `UndoSettings.Default` if nothing is stored. An unreadable, null or invalid entry logs `new EventId(11002, "UndoSettingsUnusable")` as warning and returns the default.
- **`SpoolManager`:**
  - Keep `stockHistory` in a field.
  - The public `CreateSpool` and `UpdateSpool` call private overloads with the kind as first parameter (`InitialStock` and `Correction`); the previous bodies move there and pass the kind to `ChangeSpool`. `TryAdd` is merged into the creation.
  - Both imports (JSON and legacy) call the private overloads with `StockMovementKind.Import`, for new and for existing foils.
  - In `UpdateSpool` the amount of a spool that no longer exists becomes `Math.Max(0, amount.Value)`, like in `CreateSpool`.
  - `RunDecrement`, `RunIncrement` and `RunReturn` call `BookSingle` with `Withdrawal`, `Receipt` and `Return`.
  - `CorrectStock`: throws `ArgumentException` if `StockCorrection.AreValid` is false, because on the first visit the UI calls the manager without the endpoint. Otherwise returns the result of the repository and logs `new EventId(2018, "StockCorrected")` as information with the number, or `new EventId(2019, "StockCorrectionRejected")` as debug.
- **Critical code:**
  ```csharp
  // Reads the setting before the repository is locked. The stream starts with the current value.
  private async Task BookSingle(SpoolData model, StockMovementKind kind)
  {
      UndoSettings settings = await _stockHistory.Settings.FirstAsync();
      await _repository.BookSingle(model.Id, kind, TimeSpan.FromMinutes(settings.Minutes)).ConfigureAwait(false);
  }
  ```
- **Do not:** keep the latest setting in a field through a subscription; a booking directly after saving could use the old value.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 587 passed, 6 skipped.

### [x] Step 5: Connect server and client

- **Files:** `Host/Services/StockHistoryManagerApi.cs` (create), `Host/Services/SpoolManagerApi.cs`, `EventsApiHelper.cs`, `Host/Program.cs`, `Client/Core/` `ISpoolManagerApi.cs`, `SpoolManagerApi.cs`, `StockHistoryManagerApi.cs`, `IEventApiConnection.cs`, `IEventApi.cs`, `EventApi.cs`, `ClientCoreConfig.cs` (modify)
- **Change in the host:**
  - `StockHistoryManagerApi` follows `OrderLevelManagerApi` with the base path `/api/stock-history-manager`, `MapGet("/movements", GetMovements)` and `MapPut("/settings", SaveSettings)` (422 with the `ErrorMessage`, otherwise 200). `GetMovements` takes `[FromQuery] EntityId? foil, StockMovementGroup? group, long? before, long? from` and returns 400 for a group that `Enum.IsDefined` does not know, because the binding also accepts other numbers.
  - `SpoolManagerApi`: `MapPost("/return", RunReturn)` like `RunIncrement`; `MapPost("/correct", CorrectStock)` with `[FromBody] ImmutableList<StockCorrection>`, 400 through `TypedResults.Problem` if `AreValid` is false, otherwise 200 with the `bool`.
  - `Program.cs`: register the endpoints after `OrderLevelManagerApi`.
  - `EventsApiHelper`: inject `IStockHistoryManager` after `IOrderLevelManager`; send `Foils` with `SerializeChangeSet` and `Settings` with `SerializeC` under the names in `SsEventNames`.
- **Change in the client:**
  - `ISpoolManagerApi`: `[Post("/return")] Task RunReturn([Body] SpoolData model)` and `[Post("/correct")] Task<bool> CorrectStock([Body] ImmutableList<StockCorrection> corrections)`; `SpoolManagerApi` calls them.
  - `IEventApiConnection` and `IEventApi`: properties `StockHistoryFoils` and `UndoSettings`, after `OrderLevelSettings`. `EventApi`: the foils like `CurrentSpools` (an `IntermediateCache` with `ReadChanges`, also cleared in `ClearCollections`), the settings like `OrderLevelSettings`.
  - `StockHistoryManagerApi`: streams from `events`; `GetMovements` passes the id as `"D"` text, the group as its name and both numbers; `SaveSettings` like in `OrderLevelManagerApi` with `Rücknahme von Buchungen` as name of the fallback error.
  - `ClientCoreConfig`: register `IStockHistoryManagerApi` with `api/stock-history-manager` (no leading slash) and `IStockHistoryManager` as scoped.
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 306 passed.

### [x] Step 6: Add "Rückgabe" and the way to the correction page

- **Files:** in `UI`: `ViewModels/Foil/FoilViewModel.cs`, `ViewModels/Foil/FoilsViewerViewModel.cs`, `Components/Foil/FoilCard.razor`, `Pages/FoilsViewer.razor` (modify)
- **Change:**
  - `FoilViewModel(ReadySpoolModel model, IObservableCache<StockHistoryFoil, EntityId> history, ErrorDispatcher errorDispatcher)` with the reactive `bool HasConsumption` and `ReturnCommand`, which books `Model.RunReturn()` through the existing `Book`.
  - `FoilsViewerViewModel`: new parameter `IStockHistoryManager stockHistoryManager` after `spoolManager`. Before the categories are built: `IObservableCache<StockHistoryFoil, EntityId> history = stockHistoryManager.Foils.ObserveOnUserInterface().AsObservableCache().DisposeWith(CompositeDisposable);`, passed to each `FoilViewModel`.
  - `FoilCard`: after the existing actions a second `<FlareCardActions Style="justify-content: center">` with a `FlareButton` `Rückgabe` (`ButtonVariant.Text`, `Tooltip="Nicht gebrauchte Rolle zurückgeben"`, `AriaLabel` `Rückgabe einer Rolle von 50`) in a `CommandHelper`.
  - `FoilsViewer`: first in the `FlareStack` of `HeaderEnd` `<FlareButton Variant="ButtonVariant.Outlined" Href="correction">Bestand korrigieren</FlareButton>`.
- **Critical code** in `FoilViewModel`; the subscription belongs at the start of the constructor after `Model = model`:
  ```csharp
  history.Watch(model.Data.Id)
         .Subscribe(change => HasConsumption = change.Reason != ChangeReason.Remove && change.Current.Consumption > 0)
         .DisposeWith(CompositeDisposable);

  private IObservable<bool> CanReturn()
      => this.WhenAnyValue(m => m.Amount, m => m.HasConsumption, (amount, hasConsumption) => amount.CanIncrement && hasConsumption)
             .CombineLatest(
                  IncrementCommand.IsExecuting.StartWith(false),
                  DecrementCommand.IsExecuting.StartWith(false),
                  (isPossible, isAdding, isRemoving) => isPossible && !isAdding && !isRemoving);
  ```
- **Do not:** write `/correction`; targets must be relative to the base.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 51 failed: all of Count, Panel, History and Zone, and `ShowsFoilAndPriceAreas`. Card passes.

### [x] Step 7: Build the correction page

- **Files:** in `UI`: `ViewModels/Foil/StockCorrectionRowViewModel.cs`, `StockCorrectionCategory.cs`, `StockCorrectionViewModel.cs`, `Components/Foil/StockCorrectionRow.razor`, `Pages/Correction.razor.cs` (create), `Pages/Correction.razor`, `CelloManagerUI.cs` (modify)
- **Read first:** `.claude/skills/flare-blazor/SKILL.md`, `Pages/FoilsViewer.razor`, `ViewModels/Foil/CustomOrderViewModel.cs`, `Components/Foil/OrderLevelRow.razor`
- **`StockCorrectionRowViewModel(ReadySpoolModel model, Action inputChanged, ErrorDispatcher errorDispatcher)`**, not registered:
  - `Model`, `Label` (`Matt 50`), reactive `int Stock`, `string? Error`, `string? Result`; `int? Counted` and `int? Difference` as below; `Update(model)` sets model and stock and reviews again; `ToCorrection()` returns id, counted amount and `_shown`.
  - `Error`: `Der Wert muss zwischen 0 und 32766 liegen.` with the limit from `StockCorrection.MaxAmount`.
- **`StockCorrectionCategory(string Name, IReadOnlyList<StockCorrectionRowViewModel> Rows)`**, a record.
- **`StockCorrectionViewModel(ErrorDispatcher, ISpoolManager, NavigationManager)`**, scoped:

  | Member | Behavior |
  | --- | --- |
  | `Categories`, `SelectedCategory` | Grouped and sorted with `ReadySpoolSorter` like in `FoilsViewerViewModel.GroupByCategory` |
  | `Summary` | `2 gezählt, 1 Abweichung`; `Abweichungen` for every other number. Counts the rows with a `Difference`, and those where it is not 0 |
  | `Start()` | Closes the dialog and empties all fields, `Message` and `Problem` |
  | `BookCommand` | Enabled if a difference is not 0 and no row has an `Error`. Sends all differences that are not 0. False: `Problem` = `Es wurde nichts gebucht, weil es eine der gezählten Folien nicht mehr gibt.`, input stays. True: empties the fields, then `Message` = `1 Korrektur wurde gebucht.` or `2 Korrekturen wurden gebucht.` Exceptions go to `ErrorDispatcher.Send`. `IsBooking` is true meanwhile |
  | `GoBackCommand`, `StayCommand`, `DiscardCommand` | With any input (also an invalid one) "back" opens `IsLeaveDialogOpen`, otherwise and after discarding it navigates to `cellomanager` |
  | Any input | Clears `Message` and `Problem` and reviews `Summary` |
  | `Dispose(bool)` | Also disposes all rows |

- **`Correction.razor`**: replaces the stub; `@page "/correction"`, `InAppPageTitle` `Bestand korrigieren`, inherits `ReactiveInjectableComponentBase<StockCorrectionViewModel>`. The code-behind (partial class `Correction`) calls `ViewModel?.Start()` in `OnInitialized` before the base call. In a `FlareStack`:
  1. `Zurück zu den Folien` (`ButtonVariant.Text`, `LeadingIcon` with `<FlareIconView Value="FlareIcons.ArrowBack"/>`), always visible;
  2. without categories the `FlareEmptyState` of `FoilsViewer`; otherwise `FlareTabs Lazy` like there. Each tab has a `FlareStack` with `Gap="FlareSpacing.Small"` and `Style="max-width: 43rem; margin-inline: auto"`, in it a `FlareStack Row aria-hidden="true"` with the headings `Folie`, `Bestand`, `Gezählt`, `Abweichung` (`TypographyScale.LabelLarge`, `Style="flex: 1 1 0"`) and the rows with `@key="row"`;
  3. below the tabs, also only with categories, a centered `FlareStack Row Wrap` with `Summary` and `Korrekturen buchen` (`Filled`);
  4. `Problem` and `Message` as `FlareAlert` with `Error` and `Success`.

  After the stack a `FlareDialog` `Eingaben verwerfen?` with `CloseOnEsc` and `@bind-Visible`, the text `Die gezählten Mengen sind noch nicht gebucht und gehen verloren.` and the buttons `Abbrechen` and `Verwerfen`.
- **Critical code**, row view model:
  ```csharp
  // The stock that was shown when the amount was entered. Later bookings must not change the booked difference.
  private int _shown;

  /// <summary>The input; null means not counted.</summary>
  public int? Counted
  {
      get;
      set
      {
          if(field == value)
          {
              return;
          }

          _shown = Stock;
          this.RaiseAndSetIfChanged(ref field, value);
          Review();
          _inputChanged();
      }
  }

  /// <summary>The valid difference to the stock; null if nothing valid was entered.</summary>
  public int? Difference => Counted is { } counted and >= 0 and <= StockCorrection.MaxAmount ? counted - _shown : null;

  private void Review()
  {
      Error = Counted is not null && Difference is null ? $"Der Wert muss zwischen 0 und {StockCorrection.MaxAmount} liegen." : null;
      Result = Difference is { } difference ? Describe(difference) : null;
  }

  private string Describe(int difference)
  {
      string text = difference == 0 ? "stimmt" : difference.ToString("+0;\u22120", CultureInfo.InvariantCulture);
      return Stock == _shown ? text : $"{text}, danach {StockCorrection.Apply(Stock, _shown + difference, _shown)}";
  }
  ```
  (`RaiseAndSetIfChanged` needs `using ReactiveUI.Reactive;`.) Page view model, subscribed with `spoolManager.CurrentSpools.ObserveOnUserInterface().ToCollection()`:
  ```csharp
  private void Receive(IReadOnlyCollection<ReadySpoolModel> models)
  {
      // The list is also empty for a moment while a lost connection is restored. The input must survive that.
      if(models.Count == 0)
      {
          Categories = [];
          ReviewInput();
          return;
      }

      Dictionary<EntityId, StockCorrectionRowViewModel> previous = _rows;
      _rows = models.ToDictionary(model => model.Data.Id, model => GetRow(previous, model));
      Categories = GroupByCategory(_rows.Values);
      foreach ((EntityId _, StockCorrectionRowViewModel removed) in previous.Where(row => !_rows.ContainsKey(row.Key)))
      {
          removed.Dispose();
      }

      ReviewInput();
  }

  private StockCorrectionRowViewModel GetRow(Dictionary<EntityId, StockCorrectionRowViewModel> previous, ReadySpoolModel model)
  {
      if(!previous.TryGetValue(model.Data.Id, out StockCorrectionRowViewModel? row))
      {
          return new StockCorrectionRowViewModel(model, ChangeInput, ErrorDispatcher);
      }

      row.Update(model);
      return row;
  }
  ```
  `StockCorrectionRow.razor`, inheriting `ReactiveComponentBase<StockCorrectionRowViewModel>`:
  ```razor
  <FlareStack Row Align="FlareAlignItems.Center">
      <FlareText Style="@CellStyle">@ViewModel.Label</FlareText>
      <FlareText Style="@CellStyle">@ViewModel.Stock</FlareText>
      <FlareNumericField TValue="int?" Immediate SelectAllOnFocus Disabled="Disabled" Style="@CellStyle"
                         InputAttributes="@FieldAttributes" @bind-Value="ViewModel.Counted" ErrorText="@ViewModel.Error"/>
      <FlareText Style="@CellStyle" role="status">@ViewModel.Result</FlareText>
  </FlareStack>

  @code {
      // Equal columns below the headings of the page.
      private const string CellStyle = "flex: 1 1 0; min-width: 0";

      [Parameter]
      public bool Disabled { get; set; }

      private Dictionary<string, object> FieldAttributes => new(StringComparer.Ordinal) { ["aria-label"] = $"Gezählte Menge von {ViewModel?.Label}" };
  }
  ```
- **Register** `StockCorrectionViewModel` in `CelloManagerUI.Register`.
- **Do not:** name the page class `StockCorrection`, which clashes with the record. Do not clear the rows while the list is empty; that also happens while a lost connection is restored.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 35 failed: Panel, History, Zone and `ShowsFoilAndPriceAreas`.

### [x] Step 8: Add the time to the options

- **Files:** in `UI`: `ViewModels/Foil/UndoSettingsViewModel.cs`, `Components/Foil/UndoSettingsPanel.razor` (create), `Pages/Options.razor`, `CelloManagerUI.cs` (modify)
- **Read first:** `ViewModels/Foil/OrderLevelSettingsViewModel.cs`, `Components/Foil/OrderLevelSettingsPanel.razor`
- **`UndoSettingsViewModel(ErrorDispatcher, IStockHistoryManager)`:** follows `OrderLevelSettingsViewModel` with one value: reactive `int? Minutes`, `bool IsLoaded`, `string? Message`, `string? Rejection`, `[ObservableAsProperty] string? Error`, field `int? _loaded`.
  - `Error`, only while `IsLoaded`: `Bitte einen Wert eingeben.` without a value, otherwise `new UndoSettings(value).FindProblem()`. "Speichern" is enabled if `IsLoaded` and there is no such problem; compute it from `Minutes`, not from `Error`.
  - A received setting is ignored if `_loaded` is not null and `Minutes != _loaded`; otherwise it sets `_loaded`, `Minutes` and `IsLoaded`.
  - Saving: a returned error goes to `Rejection`; success sets `_loaded`, then `Message` = `Die Zeit für Rücknahmen wurde gespeichert.`; exceptions go to `ErrorDispatcher.Send`. A change of `Minutes` clears `Message`.
- **`UndoSettingsPanel`** in a `FlareStack`: heading `Rücknahme von Buchungen` (`TitleMedium`); text (`BodySmall`) `Ein „+“ kurz nach einem „−“ derselben Folie nimmt die Entnahme zurück, statt neue Ware zu buchen. Umgekehrt nimmt „−“ ein „+“ zurück.`; the field; `Rejection` and `Message` like in the pattern; `Speichern` (`Filled`) in a `FlareStack Row`.
  ```razor
  <FlareNumericField TValue="int?" Label="Gegenklick gilt als Rücknahme innerhalb von" Suffix="Minuten" HelperText="0 = nie"
                     Required Immediate SelectAllOnFocus Disabled="!ViewModel.IsLoaded" @bind-Value="ViewModel.Minutes" ErrorText="@ViewModel.Error"/>
  ```
- **Change in `Options`:** between the two frames of the tab "Cello Manager" a third `FlarePaper` with the parameters of the first one (`UpperFrameStyle`).
- **Register** `UndoSettingsViewModel`.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 26 failed: History, Zone and `ShowsFoilAndPriceAreas`.

### [x] Step 9: Show the history in the editor

- **Files:** in `UI`: `ViewModels/Foil/StockHistoryViewModel.cs`, `StockHistoryFoilOption.cs`, `StockMovementModel.cs`, `Components/Foil/StockHistoryPanel.razor`, `wwwroot/browserTime.js` (create), `BrowserTimeZone.cs`, `Pages/FoilEditor.razor`, `CelloManagerUI.cs` (modify)
- **`browserTime.js`:** exports `getTimeZone()`, which returns `Intl.DateTimeFormat().resolvedOptions().timeZone`.
- **`BrowserTimeZone`:** in the browser (`OperatingSystem.IsBrowser()`) `TimeZoneInfo.Local`. Otherwise it imports `./_content/CelloManager.UI/browserTime.js`, calls `getTimeZone` and uses `TimeZoneInfo.FindSystemTimeZoneById`, once per instance. Any exception is logged as debug and gives `TimeZoneInfo.Local`. Register it as scoped `IBrowserTimeZone`.
- **`StockHistoryFoilOption(EntityId Id, string Label)`**: record; label `Matt 50` or `Matt 50 (gelöscht)`.
- **`StockMovementModel`**: record `(long Number, string TimeText, string Foil, string Kind, string AmountText, int Stock)` with `Create(StockMovement movement, TimeZoneInfo timeZone)`: time as `dd.MM.yyyy HH:mm` with the invariant culture, foil as `Matt 50`, amount with the format `"+0;\u22120;0"`. Kinds: `Entnahme`, `Zugang`, `Rücknahme` (both), `Rückgabe`, `Lieferung`, `Korrektur`, `Import`, `Anfangsbestand`, `Löschung`.
- **`StockHistoryViewModel(ErrorDispatcher, IStockHistoryManager, IBrowserTimeZone)`**, scoped: reactive `Foils`, `SelectedFoil`, `SelectedGroup`, `Movements`, `HasOlder`, `IsLoaded`; static `Groups` (`IReadOnlyList<StockMovementGroup?>` with all values) and `GetName(StockMovementGroup?)`: `Verbrauch`, `Zugänge`, `Korrekturen`, null `Alle Bewegungen`; `ShowOlderCommand` enabled by `HasOlder`. `Receive` sorts the options by category and name with `ReadySpoolSorter`.
- **Critical code:**
  ```csharp
  // All requests run one after the other; whatever arrives in the meantime is only noted.
  private bool _isLoading;
  private bool _needsRefresh;
  private bool _wantsOlder;

  // The number of the oldest shown movement; null shows the newest page.
  private long? _oldest;

  /// <summary>Starts without filters and follows new movements until the result is disposed.</summary>
  public IDisposable Open()
  {
      SelectedFoil = null;
      SelectedGroup = null;
      CompositeDisposable subscriptions = new();
      this.WhenAnyValue(m => m.SelectedFoil, m => m.SelectedGroup, (foil, group) => (foil?.Id, group))
          .DistinctUntilChanged()
          .Subscribe(_ => ChangeFilter())
          .DisposeWith(subscriptions);
      _stockHistoryManager.Foils.ObserveOnUserInterface().ToCollection().Subscribe(Receive).DisposeWith(subscriptions);
      return subscriptions;
  }

  private Task ShowOlder()
  {
      _wantsOlder = true;
      return Load();
  }

  private void ChangeFilter()
  {
      _oldest = null;
      _wantsOlder = false;
      Movements = [];
      HasOlder = false;
      IsLoaded = false;
      Refresh();
  }

  // At the end of Receive, after Foils was set:
  // The list is also empty for a moment while a lost connection is restored. The filter must survive that.
  if(SelectedFoil is { } selected && Foils.Count > 0)
  {
      SelectedFoil = Foils.FirstOrDefault(foil => foil.Id == selected.Id);
  }

  Refresh();

  private void Refresh()
  {
      _needsRefresh = true;
      _ = Load();
  }

  private async Task Load()
  {
      if(_isLoading)
      {
          return;
      }

      _isLoading = true;
      try
      {
          TimeZoneInfo timeZone = await _timeZone.Get().ConfigureAwait(true);
          while (_needsRefresh || _wantsOlder)
          {
              await LoadNext(timeZone).ConfigureAwait(true);
          }
      }
      catch (Exception error)
      {
          _wantsOlder = false;
          _needsRefresh = false;
          ErrorDispatcher.Send(error);
      }
      finally
      {
          _isLoading = false;
      }
  }

  // A refresh reads everything from the oldest shown movement on, so that no change of the shown rows is missed.
  private async Task LoadNext(TimeZoneInfo timeZone)
  {
      (EntityId? Foil, StockMovementGroup? Group) filter = (SelectedFoil?.Id, SelectedGroup);
      bool isRefresh = _needsRefresh || _oldest is null;
      StockMovementQuery query = new(filter.Foil, filter.Group, isRefresh ? null : _oldest, isRefresh ? _oldest : null);
      _wantsOlder = _wantsOlder && isRefresh && _oldest is not null;
      _needsRefresh = _needsRefresh && !isRefresh;

      StockMovementPage page = await _stockHistoryManager.GetMovements(query).ConfigureAwait(true);
      if(filter != (SelectedFoil?.Id, SelectedGroup))
      {
          return;
      }

      IEnumerable<StockMovementModel> rows = page.Movements.Select(movement => StockMovementModel.Create(movement, timeZone));
      Movements = isRefresh ? [.. rows] : [.. Movements, .. rows];
      _oldest = Movements.Count > 0 ? Movements[^1].Number : null;
      HasOlder = page.HasOlder;
      IsLoaded = true;
  }
  ```
  `StockHistoryPanel.razor`, inheriting `ReactiveInjectableComponentBase<StockHistoryViewModel>`:
  ```razor
  <FlareStack Row Wrap StretchItems>
      <FlareSelect TValue="StockHistoryFoilOption" Label="Folie" NullOption="Alle" Searchable NoResultsText="Keine Folie gefunden"
                   Items="ViewModel.Foils" ItemLabel="@(foil => foil.Label)" @bind-Value="ViewModel.SelectedFoil"/>
      <FlareSelect TValue="StockMovementGroup?" Label="Anzeigen" NullOption="@StockHistoryViewModel.GetName(null)"
                   Items="StockHistoryViewModel.Groups" ItemLabel="@(group => StockHistoryViewModel.GetName(group))" @bind-Value="ViewModel.SelectedGroup"/>
  </FlareStack>
  @if(ViewModel.Movements.Count > 0)
  {
      <FlareDataGrid Items="ViewModel.Movements" RowKey="@(movement => movement.Number)" TableAriaLabel="Verlauf" Dense>
          <Columns>
              <FlareColumn Title="Zeit" Field="@(movement => movement.TimeText)"/>
              <FlareColumn Title="Folie" Field="@(movement => movement.Foil)"/>
              <FlareColumn Title="Art" Field="@(movement => movement.Kind)"/>
              <FlareColumn Title="Menge" Field="@(movement => movement.AmountText)" Align="ColumnAlign.End"/>
              <FlareColumn Title="Bestand" Field="@(movement => movement.Stock)" Align="ColumnAlign.End"/>
          </Columns>
      </FlareDataGrid>
  }
  else if(ViewModel.IsLoaded)
  {
      <FlareEmptyState Title="Keine Bewegungen vorhanden"/>
  }

  @code {
      private IDisposable? _session;

      protected override void OnInitialized()
      {
          _session = ViewModel?.Open();
          base.OnInitialized();
      }

      protected override void Dispose(bool disposing)
      {
          // The view model outlives the page and must not load movements that nobody sees.
          if(disposing) _session?.Dispose();
          base.Dispose(disposing);
      }
  }
  ```
  Both are in an outer `FlareStack`; after the grid, if `HasOlder`, a centered `FlareStack Row` with the button `Ältere anzeigen` (`Tonal`).
- **Change in `FoilEditor`:** a fourth `<FlareTab Key="history" Label="Verlauf">` with the panel. **Register** the view model.
- **Do not:** insert new movements from the event stream into the list yourself; only a new read keeps filters, renames and gaps correct. Do not use `DateTime.ToLocalTime()`.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests`, then `dotnet build Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting`
- **Expected:** 438 passed; build without errors and without `RZ10012`.

### [x] Step 10: Update the documentation

- **Files:** `AGENTS.md`, `CHANGELOG.md`, `docs/service-specification.md`, `docs/ideas.md` (modify)
- **Change:**
  - `AGENTS.md`: in the list of routes add `/api/stock-history-manager` after `/api/order-level-manager`.
  - `docs/service-specification.md`: in "Used ranges" add `11000 stock history` after `10000 mail templates`. In "5. Repository" add two points: every change of a stock names its `StockMovementKind` and is recorded by `SpoolRepository` in the same work item, so no other code may write the amount; data that grows without a limit, such as the movements in `StockLedger`, is not cached but read page by page, and a small cached summary announces changes.
  - `docs/ideas.md`: "Demand forecast" becomes `(large, needs the AI foundation)`, without the consumption history.
  - `CHANGELOG.md` (German), `## [Unveröffentlicht]`, `### Neu`, three entries: every change of the stock is recorded, and the tab „Verlauf“ in the editor shows it with filters, starting with the current stock at the update; „Bestand korrigieren“ on the page „Folien“ books counted amounts together, without counting them as consumption; „Rückgabe“ on the foil card books an unused spool back, and a click on „+“ shortly after „−“ (or the other way round) takes the booking back, with the time set in the options, tab „Cello Manager“ (initially 5 minutes).
- **Do not:** change the status in `docs/features/stock-history.md` or the marks `(approved)` in the other specifications. The reviewer does that.
- **Run:** `git diff --stat -- AGENTS.md CHANGELOG.md docs`
- **Expected:** exactly these four files.

### [x] Step 11: Verify everything

- **Run:** the four test commands, `dotnet build CelloManager.slnx`, `git diff d29c7063ed61e14e13ff752feb6d2ef5c2a3a9b4 -- Src/ColloManager.Services.Tests Src/CelloManager.Core.Tests Src/CelloManager.UI.Tests Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests Src/CelloManager.Data/Migrations/20260126154656_Initial.cs Src/CelloManager.Data/Migrations/20261210203554_AddOptions.cs` and `git grep -n -e NotImplementedException -e _spoolOperator -- Src ":!*Tests*"`
- **Expected:** 227, 587 (6 skipped), 438 and 306 passed; build without errors; the last two commands print nothing.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--DatabaseDirectory=C:\Temp\cello` and use an HTTP address other than `localhost`. Its database is migrated by this. Check once on the first visit (server) and once after a reload (WebAssembly).

1. "Folien": "Bestand korrigieren" stands beside the two other buttons and wraps at 375 px; it is not in the menu. "Rückgabe" is centered below "−" and "+".
2. "−" and then "Rückgabe" in one browser: a second one updates the card, the button and the open history without reloading.
3. "Bestand korrigieren": type an amount, take a spool in a second browser, and the row reads like "−3, danach 4". Tab and Enter work; an error is at the field. At 375 px all four columns are visible without horizontal scrolling.
4. Going back with input opens the dialog; Esc and "Abbrechen" keep the input.
5. "Verlauf": typing in "Folie" narrows the options; both filters work by keyboard; "Ältere anzeigen" keeps the position; at 375 px the table scrolls inside its frame.
6. The time in the history is that of the browser on the first visit as well. Use a browser with another time zone.
7. Options, tab "Cello Manager": three equally wide frames with equal gaps; "0" can be saved and then "−", "+" appear as "Entnahme" and "Zugang". Save 5 again at the end.
8. After the first start every foil in the development database has exactly one "Anfangsbestand"; a second start adds none.

An agent can perform all of them.

## Handover

Leave all changes uncommitted on `task/stock-history`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because endpoints are added, and additionally:

- sets the status of `docs/features/stock-history.md` to `implemented`;
- removes the marks `(approved)` and merges the requirements with their predecessors where they extend them: `foil-viewer.md` R9 and R10 (also its section "Verhalten"), `data-transfer.md` R1 (both entries become one), `app-layout.md` R10 (its second entry goes into the table: content of the tab "Cello Manager");
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Record the stock history and book corrections

Every change of the stock is stored with its time and kind in the same
transaction as the stock itself. The editor shows the movements in a new
tab, a page books counted amounts as corrections, and an unused spool
can be returned. An opposite click within a configurable time takes a
booking back, so that the consumption stays correct.

The migration gives every existing foil its current stock as the first
movement. A lock that an interrupted migration left behind no longer
blocks the next start.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [x] R1 to R8, R14, R15 and the error cases of the server: Core and Services tests pass unchanged (steps 1 to 4)
- [x] API and live events: hosting tests pass unchanged (step 5)
- [x] R10 to R25 in the user interface: UI tests pass unchanged (steps 6 to 9)
- [x] R9: no member or endpoint changes movements (diff review)
- [x] Existing migrations unchanged, model and migration match (steps 2 and 11)
- [x] No stub left, no `RZ10012` (steps 9 and 11)
- [x] Changelog and documentation updated, status and marks left to the reviewer (step 10)
- [x] UI checks done by the reviewer
