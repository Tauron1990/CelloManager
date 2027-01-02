# Consumption of jobs

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because the change follows existing patterns in every layer, and the only delicate parts (decimal arithmetic, streams that start at once, updating completed rows without loading them again) are decided here and were compiled and run against all acceptance tests.
- **Goal:** The job list shows below the number of sheets how many meters and rolls of foil each part needs. A surcharge for waste can be set in the options and applies to all jobs.
- **Specification:** [docs/features/jobs.md](../../docs/features/jobs.md), R56 to R62, the section "Verbrauch" and the matching rows of "Fehler- und Grenzfälle"

## Acceptance criteria

`Contract`, `Core`, `List`, `Panel`, `Api` and `Events` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R56 | Meters = length in cm / 100 × sheets × sides × (1 + surcharge / 100); the width does not count | Contract `MetersFollow...` |
| R57 | Rolls = meters / length of a roll of the category of the foil | Contract `RollsFollow...`, `OnlyTheCategory...` |
| R58 | Shown values are always rounded up, meters to integers, rolls to one decimal, rolls from the unrounded meters | List `ConsumptionIsAlwaysRoundedUp`, `RollsAreNotCalculated...` |
| R59 | Without a valid length only meters, no hint; a price of 0 does not matter | Contract `ListContainsOnlyValid...`; List `WithoutALength...` |
| R60 | Both tabs, in the column "Bogen" and on the card, no column of its own | List `TableShows...`, `CardShows...`; UI checks 1 to 3 |
| R61 | Only displayed; follows job, length and surcharge in all browsers without reloading, also for completed parts | List `ChangesFromOtherBrowsers...`, `OlderJobs...`, `ClosedPage...`; Core `OnlyChangedLengths...`, `EveryChange...`; Api `ChangesArrive...`; Events; UI check 5 |
| R62 | 0 to 100 %, at most one decimal, required, 0 by default, locked and explained while invalid, checked again by the server, changeable in every browser | Contract `SurchargeHasLimits`; Core `SurchargeStarts...`, `InvalidSurcharge...`; Panel, every test; Api `ClientCanChangeTheSurcharge`, `IncompleteRequest...`; UI check 4 |
| Missing foil | Consumption still shown, by the length of its category | List `MissingFoil...` |
| Lengths not loaded yet | Meters only; the rolls follow without reloading | List `WithoutALength...(isLoaded: False)` |
| Another browser saves while typing | The unsaved input stays | Panel `ChangesFromOtherBrowsers...`, `ClearedField...` |
| Saving fails | Snackbar, the input stays | Panel `FailedRequest...`, `RejectionIsShown...` |
| Stored surcharge unusable | 0 % and a warning in the server log | Core `UnusableSurcharge...` |
| Extreme values | No overflow or division by zero | Contract `TinyLength...`; List `ConsumptionIsAlwaysRoundedUp` |

## Scope

Paths are relative to `Src`. `Services` is `ColloManager.Services`, `Core` is `CelloManager.Core`, `UI` is `CelloManager.UI`, `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** `Services/Logic/Jobs/ConsumptionSettings.cs`, `JobConsumption.cs`; `Services/Logic/Foil/SpoolPriceManager/RollLengthList.cs`; `Core/Logic/Jobs/JobConsumptionStore.cs`, `JobManager.cs`; `Core/Logic/Foil/SpoolPriceManager.cs`; `Client/Core/JobManagerApi.cs`, `SpoolPriceManagerApi.cs`, `EventApi.cs`
- **Modify:** `Core/Data/SpoolRepository.cs`; `Host/Services/JobManagerApi.cs`, `EventsApiHelper.cs`; `Client/Core/IJobManagerApi.cs`; `UI/CelloManagerUI.cs`, `UI/Pages/Options.razor`; in `UI/ViewModels/Jobs/` `JobTexts.cs`, `JobRowModel.cs`, `JobsViewModel.cs`, `CompletedJobsViewModel.cs`; in `UI/Components/Jobs/` `JobTable.razor`, `JobCards.razor`
- **Create (new files):** in `UI/ViewModels/Jobs/` `JobConsumptionBasis.cs`, `JobConsumptionViewModel.cs`; `UI/Components/Jobs/JobConsumptionPanel.razor`
- **Documentation:** `CHANGELOG.md`; in `docs/features/` `jobs.md`, `foil-prices.md`, `app-layout.md`, `live-updates.md`
- **Already complete in the commit of the tests:** `RollLength`, `IJobManager`, `ISpoolPriceManager`, `SsEventNames`, `SerializerContext`, `IEventApi`, `IEventApiConnection`, the registration in `LogicModule`.
- **Unchanged:** database schema and migrations, packages, `JobStore`, `OptionsRepository`, `docs/ideas.md`, `AGENTS.md`, `docs/service-specification.md` and the root `README.md` (no new API path, no new way to the client).
- **Out of scope:** everything for several machines, the stock check (also its percentage in the same frame, R73) and the PDF of the server.

## Decisions, facts and assumptions

- **Where the calculation lives:** in `ColloManager.Services`, because later steps need the unrounded values on the server too. Rounding is only formatting and belongs to `JobTexts`.
- **`decimal` instead of `double`:** everything is rounded up, so a floating-point error of 1e-13 would show one meter or 0.1 rolls too much.
- **The lengths are one value, not a change set:** the browser gets the complete list, so it does not flicker after an interruption, and an empty list differs from a missing one. The category of a price is the name of the price.
- **Where the surcharge lives:** in the options of `spools.db` under the key `JobConsumption`, in the existing `IJobManager`, event stream and `/api/job-manager`. `ConsumptionSettings` is a record of its own, so that a later setting can join it. Its type name is part of the stored data.
- **Equality:** a record compares an `ImmutableList` by reference. `RollLengthList` therefore has its own equality; otherwise every changed price would be sent as changed lengths.
- **Layout (measured in a browser at 1280 px):** with the non-breaking spaces below, the consumption breaks only behind "·", and the table fits with realistic values. Only six-digit numbers of rolls make it 2 px wider than its frame, which then scrolls; that is accepted.
- **Assumptions (details not in the specification):**
  - Lengths below 0.001 m count as missing, because dividing by them could exceed the range of `decimal`.
  - Rolls always have one decimal ("ca. 1,0 Rollen").
  - Until the server has sent the surcharge, no consumption is shown, because it could be too low.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases.
- CelloManager may be running and lock the `bin` folder of the host. Never stop it; stop and report instead.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, `ConfigureAwait(true)` in view models.
- A stream of a manager delivers its current state at once and never ends with an error.
- MVVM: checks, calculation and formatting outside the `.razor` files, commands through `CommandHelper`. `CommandHelper` awaits commands, so a command that calls the server catches every exception and sends it to `ErrorDispatcher`.
- Flare parameters: use only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German and exactly as given here, functions under 40 lines, one type per file, constructor injection, file-scoped namespaces, nullable enabled.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/job-consumption`; **base branch:** `develop`
- **Commit:** `bf2fda71a7e2c2e878851c37b6718c47df1f8295`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/ConsumptionContractTests.cs` (Contract)
  - `Src/CelloManager.Core.Tests/Jobs/`: `JobConsumptionTests.cs` (Core), `JobFixture.cs`
  - `Src/CelloManager.UI.Tests/`: `JobConsumptionListTests.cs` (List), `JobConsumptionPanelTests.cs` (Panel), `JobFinishingListTests.cs`, `OrderLevelSettingsTests.cs`, `UndoSettingsPanelTests.cs`, `FakeJobManager.cs`, `FakeSpoolPriceManager.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/`: `JobApiTests.cs` (Api), `EventReconnectTests.cs` (Events)
- **Command:** `dotnet test --project <project>`, one project after the other.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 315 passed | 342, 25 failed | `NotImplementedException`; lists compared by reference | 342 passed |
| `Src/CelloManager.Core.Tests` | 805, 797 passed, 8 skipped | 818, 13 failed, 8 skipped | `NotImplementedException` | 810 passed, 8 skipped |
| `Src/CelloManager.UI.Tests` | 676 passed | 709, 36 failed | line and frame not found | 709 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 504 passed | 511, 9 failed | `NotImplementedException`; streams not subscribed; 404 instead of 400 | 511 passed |

- Seven test cases that existed before now fail on purpose: both cases of `JobFinishingListTests.CardNamesTheFinishingBelowTheFoil` (new line), `UndoSettingsPanelTests.FrameStandsBetweenOrderLevelsAndOrderMail` (seventh frame), `OrderLevelSettingsTests.BrowserSelectsEveryNumberOfTheTabOnFocus` (twelfth number field), `EventReconnectTests.Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce` (two more streams), `JobApiTests.ChangesArriveInEveryBrowser` (new events).
- Already passing as regression guards: Contract `NothingIsAddedByDefault` and `BothSurviveTheWayToTheClient`, List `NothingIsShownBeforeTheSurchargeIsKnown`, and the new case of the rejection of foreign origins in Api.
- The planner replayed the steps below in this order in a temporary worktree; the numbers after each step come from there.

## Preflight

1. `git branch --show-current` prints `task/job-consumption`.
2. `git status --short` prints nothing.
3. `git diff bf2fda71a7e2c2e878851c37b6718c47df1f8295 -- Src` prints nothing.
4. `dotnet build CelloManager.slnx` succeeds, and the four test commands give the numbers in column "Now".

## Steps

### [ ] Step 1: Calculate the consumption

- **Files:** `Src/ColloManager.Services/Logic/Jobs/ConsumptionSettings.cs`, `JobConsumption.cs`; `Src/ColloManager.Services/Logic/Foil/SpoolPriceManager/RollLengthList.cs` (modify)
- **Change:**
  - `ConsumptionSettings.FindProblem`: outside 0 to `MaxWastePercent` gives `Der Wert muss zwischen 0 und 100 liegen.`, the 100 taken from the constant; then more than one decimal gives `Es ist höchstens eine Nachkommastelle erlaubt.`; otherwise null. `5.00` has no problem, so compare with the value rounded to one decimal.
  - `RollLengthList.Create`: one `RollLength` for each price, category `SpoolCategory.From(price.Name.Value)`, meters `(decimal)price.Lenght.Value`. Keep only lengths of at least `private const decimal MinMeters = 0.001m`, with a comment that dividing by a length close to 0 would leave the range of `decimal`. This also removes `SpoolLenght.NotSet`. Order by category with `StringComparer.Ordinal`.
  - `RollLengthList.Find`: the meters of the entry with this category, otherwise null.
  - `RollLengthList` equality by the entries and their order; `GetHashCode` adds every entry to a `HashCode`.
  - `JobConsumption.Calculate`: as below, without any rounding.
- **Follow the pattern in:** `Src/ColloManager.Services/Logic/Jobs/FinishingList.cs`, `Equals` and `GetHashCode`
- **Critical code:**
  ```csharp
  decimal meters = part.Length / 100 * part.Sheets * part.Sides * (1 + settings.WastePercent / 100);
  return new JobConsumption(meters, meters / rollLengths.Find(part.FoilCategory));
  ```
- **Do not:** use `double` in the calculation.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/ColloManager.Services.Tests`
- **Expected:** build without errors; 342 passed.

### [ ] Step 2: Store the surcharge and publish the lengths on the server

- **Files:** `Src/CelloManager.Core/Logic/Jobs/JobConsumptionStore.cs`, `JobManager.cs`; `Src/CelloManager.Core/Data/SpoolRepository.cs`; `Src/CelloManager.Core/Logic/Foil/SpoolPriceManager.cs` (modify)
- **Follow the pattern in:** `Src/CelloManager.Core/Logic/Jobs/JobRetentionStore.cs`; `JobManager.SaveRetention`
- **Change:**
  - Remove the `CS9113` lines in `JobConsumptionStore` and `JobManager`.
  - `JobConsumptionStore.Consumption`: like `Retention` of the pattern, including `DistinctUntilChanged`; a missing or unusable value gives `ConsumptionSettings.Default`. Usable is what can be read and has no `FindProblem()`.
  - `Save` stores with `SerializerContext.Instance.ConsumptionSettings` and logs `new EventId(16010, "JobConsumptionSaved")`: `The surcharge for waste was set to {WastePercent} percent`.
  - Warnings with `new EventId(16011, "JobConsumptionUnusable")`: `The stored surcharge for waste is invalid; it counts as 0 until a new one is saved`, and with the exception `The stored surcharge for waste is unreadable; it counts as 0 until a new one is saved`.
  - `JobManager.Consumption` returns the stream of the store. `SaveConsumption`: with a problem call `LogRejection(problem)` and return `new ErrorMessage("Verbrauch der Aufträge", problem)`; otherwise store and return null.
  - `SpoolRepository`: the property below, before `Prices`, with the summary that it starts with the current prices, also if there are none.
  - `SpoolPriceManager.RollLengths`: `_repository.PriceList.Select(RollLengthList.Create).DistinctUntilChanged()`.
- **Critical code:**
  ```csharp
  public IObservable<IEnumerable<PriceDefinition>> PriceList => _priceses.Connect(suppressEmptyChangeSets: false).Select(_ => PriceItems).ObserveOn(Scheduler.Default);
  ```
- **Do not:** build `RollLengths` from `Prices`; that stream stays silent while there are no prices.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.Core.Tests`
- **Expected:** 818 tests, 810 passed, 8 skipped, none failed.

### [ ] Step 3: Connect server and client

- **Files:** in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/` `JobManagerApi.cs`, `EventsApiHelper.cs`; in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/` `IJobManagerApi.cs`, `JobManagerApi.cs`, `SpoolPriceManagerApi.cs`, `EventApi.cs` (all modify)
- **Change:**
  - Host `JobManagerApi`: `api.MapPut("/consumption", SaveConsumption)` behind `/finishing`; the handler is like `SaveRetention`. An incomplete body gives 400 without further code, because the value is required in JSON.
  - `EventsApiHelper`: `SerializeC(spoolPriceManager.RollLengths, SsEventNames.RollLengths)` directly behind the line of `CompledPrice`, `SerializeC(jobManager.Consumption, SsEventNames.JobConsumption)` directly behind that of `JobFinishing`.
  - `IJobManagerApi`: `[Put("/consumption")] Task SaveConsumption([Body] ConsumptionSettings settings);`
  - Client `JobManagerApi`: `Consumption` returns `events.JobConsumption`; `SaveConsumption` uses `SendSetting` like `SaveFinishing`.
  - Client `SpoolPriceManagerApi`: `RollLengths` returns `events.RollLengths`.
  - `EventApi`: `_rollLengths` and `_jobConsumption`, each a `ReplaySubject` with buffer 1, filled by `ReadValue` and returned `AsObservable()`, like `_jobFinishing`.
- **Do not:** use `ReadList` or clear the subjects when the connection ends; the last values must stay during an interruption.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Expected:** 511 passed.

### [ ] Step 4: Show the consumption in both lists

- **Files:** in `Src/CelloManager.UI/ViewModels/Jobs/` `JobConsumptionBasis.cs` (create), `JobTexts.cs`, `JobRowModel.cs`, `JobsViewModel.cs`, `CompletedJobsViewModel.cs` (modify); in `Src/CelloManager.UI/Components/Jobs/` `JobTable.razor`, `JobCards.razor` (modify)
- **Change:**
  - `JobTexts.Format(JobConsumption consumption)`: meters with `decimal.Ceiling` and format `N0`, rolls as `decimal.Ceiling(rolls * 10) / 10` with format `N1`, both with `GermanCulture.Culture`. The text is `2.500 m · ca. 0,9 Rollen`, without known rolls `2.500 m`. Every space is the non-breaking `\u00A0` except the one between `·` and `ca.`, so that a line can only end there. Say that in the summary.
  - `public sealed record JobConsumptionBasis(ConsumptionSettings Settings, RollLengthList RollLengths)` with the method `Watch` below and `string GetText(JobPart part)`, which formats `JobConsumption.Calculate`. The summary of `Watch` explains the null at the start: the surcharge is not known yet, and a consumption without it would be too low.
  - `JobRowModel`: `public string ConsumptionText { get; private init; } = string.Empty;` and `public JobRowModel WithConsumption(JobConsumptionBasis? basis)`, a copy with the text, empty for null. `CreateOpen` and `CreateCompleted` get a last parameter `JobConsumptionBasis? consumption` and apply it to every row.
  - `JobsViewModel`: new constructor parameter `ISpoolPriceManager spoolPriceManager` behind `spoolManager`; `JobConsumptionBasis.Watch` becomes the last source of the existing `CombineLatest` and reaches `CreateOpen` through `Receive`.
  - `CompletedJobsViewModel`: new constructor parameter `ISpoolPriceManager spoolPriceManager` behind `jobManager`. Where it subscribes to `_jobManager.Jobs` today, return a `CompositeDisposable` of two subscriptions: first `Watch`, then the existing one. Each new basis is kept in the field `_consumption` and applied with `Rows = Rows.ConvertAll(row => row.WithConsumption(consumption))`. `CreateCompleted` gets `_consumption`.
  - `JobTable.razor`, column "Bogen": directly below the text with number and size, if `ConsumptionText` is not empty, `<FlareText Class="job-text">@row.ConsumptionText</FlareText>`. `JobCards.razor`: the same directly below the line `@($"{row.Sheets} Bogen · {row.Size}")`.
- **Critical code:**
  ```csharp
  public static IObservable<JobConsumptionBasis?> Watch(IJobManager jobManager, ISpoolPriceManager spoolPriceManager)
      => jobManager.Consumption.ObserveOnUserInterface()
                   .CombineLatest(
                        spoolPriceManager.RollLengths.ObserveOnUserInterface().StartWith(RollLengthList.Empty),
                        (settings, rollLengths) => (JobConsumptionBasis?)new JobConsumptionBasis(settings, rollLengths))
                   .StartWith((JobConsumptionBasis?)null);
  ```
- **Do not:** request the completed jobs again when the surcharge or a length changes, or start with `ConsumptionSettings.Default`.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 709 tests, 15 failed: the 13 cases of `JobConsumptionPanelTests`, `OrderLevelSettingsTests.BrowserSelectsEveryNumberOfTheTabOnFocus` and `UndoSettingsPanelTests.FrameStandsBetweenOrderLevelsAndOrderMail`. All `JobConsumptionListTests` pass.

### [ ] Step 5: Set the surcharge in the options

- **Files:** `Src/CelloManager.UI/ViewModels/Jobs/JobConsumptionViewModel.cs`, `Src/CelloManager.UI/Components/Jobs/JobConsumptionPanel.razor` (create); `Src/CelloManager.UI/CelloManagerUI.cs`, `Src/CelloManager.UI/Pages/Options.razor` (modify)
- **Follow the pattern in:** `JobRetentionViewModel.cs` and `JobRetentionPanel.razor` in the same folders, without the confirmation and the count of expiring jobs
- **Change:**
  - View model: `decimal? WastePercent`, `IsLoaded`, `Message`, `Rejection`, `Error` and the command `Save`.
    - `Error`: null until loaded; a missing value `Bitte einen Wert eingeben.`; otherwise `FindProblem()`.
    - `Save` is possible when loaded, with a value and without a problem. It clears `Rejection`, calls `SaveConsumption`, and then either shows the text of the returned `ErrorMessage` as `Rejection` or remembers the value as loaded and sets `Message` to `Der Zuschlag wurde gespeichert.` An exception goes to `ErrorDispatcher`; the input stays.
    - Every change of the input clears `Message`.
    - A value from the server replaces the input only if the input equals the last loaded value or nothing was loaded yet. A cleared field is unsaved input.
  - Panel: title `Verbrauch der Aufträge`; text `Dieser Zuschlag wird auf den berechneten Verbrauch aller Aufträge aufgeschlagen, zum Beispiel für Einrichten und Ausschuss.`; the field below; the alerts for `Rejection` and `Message` and the button `Speichern` as in the pattern.
  - `CelloManagerUI.Register`: `JobConsumptionViewModel` scoped, behind `JobFinishingViewModel`.
  - `Options.razor`: a new last `FlarePaper` with `JobConsumptionPanel` behind the one of `JobFinishingPanel`, with `Style="@FrameStyle"`. The paper of `JobFinishingPanel` changes to `@UpperFrameStyle`, because it is no longer the last one.
- **Critical code:**
  ```razor
  <FlareNumericField TValue="decimal?" Label="Zuschlag für Verschnitt" Suffix="%" Step="0.1"
                     Required Immediate InputAttributes="FieldAttributes.SelectOnFocus" Disabled="!ViewModel.IsLoaded"
                     @bind-Value="ViewModel.WastePercent" ErrorText="@ViewModel.Error"/>
  ```
- **Do not:** set `Min` or `Max`; as in the pattern, the view model checks the limits and explains them.
- **Run:** `dotnet build CelloManager.slnx`, then `dotnet test --project Src/CelloManager.UI.Tests`
- **Expected:** 709 passed.

### [ ] Step 6: Update the documentation

- **Files:** `CHANGELOG.md`; in `docs/features/` `jobs.md`, `foil-prices.md`, `app-layout.md`, `live-updates.md` (modify)
- **Change:**
  - `CHANGELOG.md`, last entry of "Neu" in `Unveröffentlicht`: `- Die Auftragsliste zeigt unter der Bogenzahl, wie viel Folie ein Teil ungefähr braucht, in Metern und in Rollen. Die Rollen stehen nur da, wenn im Editor unter „Preise“ eine Länge für die Kategorie gespeichert ist. Ein Zuschlag für Verschnitt lässt sich in den Optionen im Tab „Cello Manager“ einstellen; anfangs beträgt er 0 %.`
  - `jobs.md`:
    - Remove `(approved)` from the heading "Verbrauch" in "Verhalten" and from R56 to R62. Leave every other mark.
    - "Daten": in the first paragraph replace `außerdem die Frist und die Liste der Weiterverarbeitungen` by `außerdem die Frist, die Liste der Weiterverarbeitungen und der Zuschlag für Verschnitt`, and delete the paragraph `Mit R62 (approved) kommt der Zuschlag für Verschnitt hinzu.`
    - "Daten": replace the last paragraph, which begins with `Kaschierte Seiten, Format, Richtung und Bogenzahl`, by `Der Verbrauch wird nicht gespeichert, sondern aus Format, Bogenzahl, kaschierten Seiten, Zuschlag und Rollenlänge berechnet.`
    - "Abgrenzung": the first sentence starts with `Die Reihenfolge von Hand, die Prüfung des Bestands und das PDF gibt es noch nicht;`.
    - "Reihenfolge der Umsetzung": delete the row of step 1 and number the others 1 to 4. Remove `Verbrauch` from the column "Braucht"; the row "Bestandsprüfung" then has `–`. In the notes, `mit Schritt 3` becomes `mit Schritt 2`, and `Die Bestandsprüfung kann vorgezogen werden, sobald es den Verbrauch gibt.` becomes `Die Bestandsprüfung kann vorgezogen werden.`
  - `foil-prices.md`, "Verhalten", behind the first paragraph, a new one: `Aus der Länge berechnet die Auftragsliste außerdem den [Verbrauch in Rollen](jobs.md#verbrauch); der Preis spielt dafür keine Rolle.`
  - `app-layout.md`, row `Cello Manager` with `options/cellomanager`: append `, [Verbrauch der Aufträge](jobs.md#verbrauch)` behind the link to the Weiterverarbeitung.
  - `live-updates.md`, "Abgrenzung": `Einzelne Preise werden nicht live übertragen, siehe [Preise und Gesamtwert](foil-prices.md).` becomes `Einzelne Preise werden nicht live übertragen, nur der Gesamtwert und die Rollenlängen, siehe [Preise und Gesamtwert](foil-prices.md).`
- **Run:** `git diff --stat -- CHANGELOG.md docs` and `git grep -nE "R(5[6-9]|6[0-2]) \(approved\)|Verbrauch \(approved\)" -- docs`
- **Expected:** five files changed; the second command finds nothing.

### [ ] Step 7: Check everything

- **Run:** the four test commands one after the other, then `git diff --check` and `git status --short`
- **Expected:** the numbers in column "After the implementation"; no whitespace errors; only files from the scope, and no changed test file.

## UI checks for the main session

Run the host only with `--DatabaseDirectory=C:\Temp\cello`. Create a category with a price entry (length 3000), one without, and jobs with open and completed parts.

1. `jobs` at 1280 and 1920 px, tabs "Offen" and "Abgeschlossen": the consumption stands below number and size, above "Erledigt"; no new column; no horizontal scrolling of the page.
2. 375 px: the card shows the consumption as a line below the sheets; the page does not scroll horizontally.
3. A part without a stored length shows only meters.
4. `options/cellomanager`: the last frame is "Verbrauch der Aufträge" with equal distances. `101`, `2,55` and an empty field are explained and lock "Speichern". With the keyboard alone: Tab into the field selects the value, type, Tab, Enter saves.
5. Two browser windows: a changed surcharge and a changed length under "Preise" appear in the list of the other window without reloading, in both tabs.
6. After a reload the user interface runs in WebAssembly (`dotnet.native` was loaded) and shows the same values. Also open it through a non-`localhost` HTTP address.

Not possible for an agent: none known.

## Handover

Leave all changes uncommitted, report the changed files, the results of the checks and the UI checks as open, and stop. The reviewer completes the change as described in phases 6 to 8 of `Workflow.md`, moves this plan to `plans/done/` and uses this commit message, with the model that implemented it:

```text
Show the consumption of foil in the job list

The list shows below the number of sheets how many meters and rolls a part
needs, always rounded up. The rolls follow from the length that is stored for
the category of the foil. A surcharge for waste in the options applies to all
jobs. Surcharge and lengths reach every browser through the event stream.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [ ] R56 to R59: Contract and List tests pass
- [ ] R60: List tests pass; UI checks 1 to 3 (main session)
- [ ] R61: List, Core, Api and Events tests pass; UI check 5 (main session)
- [ ] R62: Contract, Core, Panel and Api tests pass; UI check 4 (main session)
- [ ] Failure and boundary cases: the tests named in the table pass
- [ ] Existing tests give their baseline result
- [ ] Documentation and changelog updated
