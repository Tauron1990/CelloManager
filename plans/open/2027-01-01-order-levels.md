# Configurable order levels

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because every step follows a pattern in the repository and the most demanding parts, reading the levels before the lock and keeping unsaved rows, are given as code that was compiled and tested against the acceptance tests.
- **Goal:** In the options the user changes from how many missing rolls a foil is ordered. The levels apply to all foils and in every browser at once; without stored levels everything is ordered as before.
- **Specification:** [docs/features/orders.md](../../docs/features/orders.md) R1 `(approved)` and R22 to R27, the three error cases "Bestellstufen (approved)" and the `(approved)` paragraph in "Daten"

## Acceptance criteria

`Rule`, `Core`, `Api`, `Events`, `Http` and `UI` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R1 | Stock plus open orders counts for each foil. The level with the highest "Ab Bedarf" that does not exceed the needed amount applies. A foil is ordered if at least as many rolls are missing as this level says; never if the needed amount is not set or 0. Without stored values the levels are 1/1, 3/2, 7/3 and 10/5 and decide as before | Rule `DefaultLevels...`, `NothingIsOrderedWithoutANeed`, `HighestReachedLevelDecidesInAnyOrder`; Core `EverySubscriberStartsWithTheCurrentLevelsOnly`; existing `OrderCompletionTests`, `CustomOrderTests` |
| R22 | If a level asks for more missing rolls than the foil needs at all, the foil is ordered as soon as no roll is left or ordered | Rule and Core `LevelAboveTheNeed...` |
| R23 | The tab "Cello Manager" shows a frame of its own, "Bestellstufen", above the order mail. Levels can be changed, added and removed there. The level from need 1 on always stays; only its missing amount can be changed | UI `LevelsAreShownInAFrameAboveTheOrderMail`, `FirstLevelStaysAndOnlyItsMissingAmountCanBeChanged`, `ChangedAddedAndRemovedLevelsAreSavedSorted`, `RemoveButtonNamesTheEnteredLevel` |
| R24 | Both values are required whole numbers from 1 to 32766, every "Ab Bedarf" occurs once, at most 20 levels. Errors are at the field and lock "Speichern". The server checks again | UI `InvalidValueIsExplained...`, `HighestValuesCanBeSaved`, `RemovingTheOtherLevelSolvesADuplicate`, `AddedLevelMustBeFilledInOrRemoved`, `AtMostTwentyLevelsCanBeAdded`; Rule `ValidLevels...`, `InvalidLevels...`; Core `InvalidLevelsAreRejectedAndChangeNothing`; Api `UnusableRequestsAreRejected`; Http `IncompleteChange_ReturnsBadRequest` |
| R25 | Only "Speichern" applies the changes, then without reloading in all browsers, also for "Bestellen" (R3) and "Bedarf übernehmen" (R18). Nothing is ordered automatically, open orders stay unchanged. Afterwards the levels are sorted by "Ab Bedarf" | Core `SavedLevelsDecide...`, `RaisedLevels...`, `LevelsAreStoredSorted...`; Api `SavedLevelsArrive...`; Events `OrderLevels_ReachEarlyAndLateSubscribers`, `Reconnect_SubscribesEveryStreamExactlyOnce`; UI `ChangedAddedAndRemoved...`, `SuccessMessageDisappearsWithTheNextChange` |
| R26 | "Standardwerte" enters the default values of R1 into the form; only "Speichern" stores them | UI `DefaultsAreEnteredButNotSaved` |
| R27 | If another browser saves while the user types here, the unsaved input stays; the last save wins | UI `ChangesFromOtherClientsAppearUnlessThereIsUnsavedInput`, `AddedEmptyLevelSurvivesAChangeFromAnotherClient` |
| Error: stored entry unreadable or invalid | The default values apply, the server log contains a warning | Core `UnusableLevelsFallBackToTheDefaultWithAWarning` |
| Error: server rejects the input | The reason is at the form, the old state stays stored | UI `RejectionIsShownAndKeepsTheInput`; Api `RejectionReachesTheClientWithItsReason` |
| Error: saving fails | Snackbar; the input stays for another attempt | UI `FailedRequestIsReportedAndCanBeRepeated` |
| Data | The levels are stored centrally in the existing table `Options` | Core `LevelsAreStoredSortedAndSurviveARestart`, `ConcurrentFirstSavesAllSucceed` |
| Before the server has answered | Nothing can be changed or saved | UI `NothingCanBeChangedBeforeTheServerHasAnswered` |

## Scope

Paths are relative to `Src`. `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** `ColloManager.Services/Logic/Foil/Orders/OrderLevelSettings.cs`, `CelloManager.Core/Logic/Foil/OrderLevelManager.cs`, `Client/Core/OrderLevelManagerApi.cs`, `Client/Core/EventApi.cs` (property `OrderLevelSettings`)
- **Modify:** `ColloManager.Services/SerializerContext.cs`; `CelloManager.Core/Logic/Foil/OrderManager.cs`; `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`; `Client/Core/ClientCoreConfig.cs`; `CelloManager.UI/CelloManagerUI.cs`, `CelloManager.UI/Pages/Options.razor`, `CelloManager.UI/Pages/Options.razor.cs`; `AGENTS.md`, `CHANGELOG.md`, `docs/service-specification.md`, `docs/features/app-layout.md`
- **Create:** `Host/Services/OrderLevelManagerApi.cs`; in `CelloManager.UI`: `ViewModels/Foil/OrderLevelViewModel.cs`, `ViewModels/Foil/OrderLevelSettingsViewModel.cs`, `Components/Foil/OrderLevelRow.razor`, `Components/Foil/OrderLevelSettingsPanel.razor`
- **Already complete in the commit of the tests:** `OrderLevel`, `IOrderLevelManager`, `IOrderLevelManagerApi`, `SsEventNames.OrderLevelSettings`, the properties in `IEventApi` and `IEventApiConnection`, the registration in `LogicModule`, the constructor parameter `levels` of `OrderManager`.
- **Unchanged:** database, migrations, packages, `IOrderManager`, `OptionsRepository`, `SpoolRepository`, the order mail, `docs/features/orders.md` (the reviewer removes the marks), `README.md` (it does not describe ordering).
- **Out of scope:** levels per foil.

## Decisions, facts and assumptions

- **Facts:** `OptionsRepository.Watch` starts with the current state, and `AddOrUpdate` returns after the cache has changed. `Settings.FirstAsync()` therefore delivers levels that were saved before.
- The callbacks of `SpoolRepository.TryAddOrder` and `Read` run synchronously inside its lock, so the levels are read before the call.
- On the first visit the user interface runs on the server and calls `OrderLevelManager` without the endpoint. The manager therefore checks everything, also null.
- `ImmutableList` compares references. Without an own equality of `OrderLevelSettings`, `DistinctUntilChanged` and the detection of unsaved input would not work.
- Status codes: 400 if `levels` or an entry is missing or a number is not an integer; 422 with the reason for everything that breaks a rule. A missing number arrives as 0 and is therefore a 422.
- A numeric field of Flare with `int?` discards characters that do not form a whole number, so the visible value is always the value of the view model. This was checked in the browser and needs no code.
- **Assumptions (details not in the specification):** the rows are sorted when "Speichern" is clicked, so they stay sorted if saving fails; a new row explains at once that its values are missing; the message about the successful save disappears with the next change; each row repeats the labels of its fields instead of a table head, so that screen readers and narrow windows need no extra solution; the remove button is the icon of the custom order dialog; a short text above the rows explains the rule.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, no threads, `ConfigureAwait(true)` in view models.
- MVVM: checks and derived values in the view model, commands through `CommandHelper`.
- Flare parameters: use only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled. The first line of every C# file in a test project is `// ReSharper disable All`.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/order-levels`; **base branch:** `develop`
- **Commit:** `249efc8fff2253a5d42ed6dc985f2f6230bbfbf7`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/OrderLevelSettingsTests.cs` (Rule)
  - `Src/CelloManager.Core.Tests/OrderLevelManagerTests.cs` (Core) and `FixedOrderLevels.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/OrderLevelApiTests.cs` (Api), `EventReconnectTests.cs` (Events), `HttpMethodTests.cs` (Http)
  - `Src/CelloManager.UI.Tests/OrderLevelSettingsTests.cs` (UI), `FakeOrderLevelManager.cs`, `EditorTestContext.cs`, `OrderMailSettingsTests.cs`
- **Command:** `dotnet test --project <project>`

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests/ColloManager.Services.Tests.csproj` | 42 passed | 79, 37 failed | `NotImplementedException`; equality by reference; type not registered | 79 passed |
| `Src/CelloManager.Core.Tests/CelloManager.Core.Tests.csproj` | 403, 397 passed, 6 skipped | 427, 24 failed, 6 skipped | `NotImplementedException` | 421 passed, 6 skipped |
| `Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj` | 286 passed | 310, 24 failed | frame "Bestellstufen" not found | 310 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CelloManager.UI.Hosting.Tests.csproj` | 253 passed | 266, 14 failed | 404 instead of the expected status, event missing, proxy not registered, `NotImplementedException` | 266 passed |

- Two tests that existed before now fail on purpose, because their fake connection also expects the new stream: `Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce`.
- Regression guard that already passes: the new case of Http `ForeignOrigin_MayNotChangeAnything`.
- The planner made all tests pass with a trial implementation in a temporary worktree, which has been removed. The 6 skipped tests were skipped before as well.

## Preflight

1. `git branch --show-current` prints `task/order-levels`.
2. `git status --short` prints nothing.
3. `git diff 249efc8fff2253a5d42ed6dc985f2f6230bbfbf7 -- Src` prints nothing.
4. The four test commands give the numbers in column "Now".

## Steps

### [ ] Step 1: Complete the contract

- **Files:** `Src/ColloManager.Services/Logic/Foil/Orders/OrderLevelSettings.cs`, `Src/ColloManager.Services/SerializerContext.cs` (modify)
- **Change in `OrderLevelSettings`:** keep the constants, signatures and comments.
  - `Default` becomes `{ get; } =` the levels 1/1, 3/2, 7/3, 10/5 (`MinNeed`/`Missing`).
  - `FindProblem` returns the first problem in this order, otherwise null. A comment says that properties missing in the JSON are null in spite of their type.
    1. `Levels` is null, contains null or has no entry with `MinNeed` 1: `Die Stufe ab Bedarf 1 fehlt.`
    2. more than `MaxLevels` entries: `Es sind höchstens 20 Stufen erlaubt.`
    3. a `MinNeed` or `Missing` outside 1 to `MaxValue`: `Jeder Wert muss zwischen 1 und 32766 liegen.`
    4. a `MinNeed` occurs twice: `Jedes „Ab Bedarf“ darf nur einmal vorkommen.`

    The numbers in the texts come from the constants.
  - `ShouldOrder` and the equality as in the critical code.
- **Change in `SerializerContext`:** register `OrderLevelSettings` after `OrderMailSettings`.
- **Critical code:**
  ```csharp
  public bool ShouldOrder(int need, int available)
      => need > 0
      && Levels.Where(level => level.MinNeed <= need).MaxBy(level => level.MinNeed) is { } reached
      && need - available >= Math.Min(reached.Missing, need);

  // The generated equality would compare only the references of the lists.
  public bool Equals(OrderLevelSettings? other) => other is not null && Levels.SequenceEqual(other.Levels);

  public override int GetHashCode() => Levels.Aggregate(0, HashCode.Combine);
  ```
- **Do not:** rename or move the two records; the type name is part of the stored data.
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests/ColloManager.Services.Tests.csproj`
- **Expected:** 79 passed. The tests of the other projects still fail.

### [ ] Step 2: Store the levels and use them for orders

- **Files:** `Src/CelloManager.Core/Logic/Foil/OrderLevelManager.cs`, `Src/CelloManager.Core/Logic/Foil/OrderManager.cs` (modify)
- **Read first:** `Src/CelloManager.Core/Logic/Foil/OrderMailManager.cs`
- **Change in `OrderLevelManager`:** follow `OrderMailManager.Settings`, `SaveSettings` and `Read`.
  - `SaveSettings`: if `FindProblem()` returns a text, log `new EventId(9001, "OrderLevelsRejected")` as debug and return `new ErrorMessage("Bestellstufen", problem)`. Otherwise store the levels sorted by `MinNeed` under `OptionKey` with `SerializerContext.Instance.OrderLevelSettings`, log `new EventId(9000, "OrderLevelsSaved")` as information with the number of levels and return null.
  - `Settings`: `options.Watch(OptionKey).Select(Read).DistinctUntilChanged()`. `Read` returns `Default` if nothing is stored. If the entry cannot be deserialized, is null or `FindProblem()` is not null, it logs `new EventId(9002, "OrderLevelsUnusable")` as warning, with the exception if there is one, and returns `Default`.
- **Change in `OrderManager`:**
  - Keep the constructor parameter in a field `_levels`.
  - `CanOrder`: pass `levels.Settings` as a further source to `CombineLatest`, after the orders; `ValidateCanOrder` takes the tuple with the levels as third item.
  - `CreateOrder` and `FindMissing` get a last parameter `OrderLevelSettings levels`.
  - `PlaceOrder` and `GetMissingPositions` (now `async`) first read the levels as in the critical code and pass them on in the callback.
  - Replace both uses of `CanSpoolOrderd` by `levels.ShouldOrder(spool.NeedAmount, spool.Amount)` and delete `CanSpoolOrderd`.
- **Critical code**, at the start of `PlaceOrder` and `GetMissingPositions`:
  ```csharp
  // Read before the repository is locked, because its callback cannot wait.
  OrderLevelSettings levels = await _levels.Settings.FirstAsync();
  ```
- **Do not:** keep the latest levels in a field through a subscription; the stream arrives on another thread, so an order directly after saving could use the old levels. Do not change `PlaceCustomOrder`.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests/CelloManager.Core.Tests.csproj`
- **Expected:** 421 passed, 6 skipped. UI and hosting tests still fail.

### [ ] Step 3: Connect server and client

- **Files:** `Host/Services/OrderLevelManagerApi.cs` (create), `Host/Services/EventsApiHelper.cs`, `Host/Program.cs`, `Client/Core/OrderLevelManagerApi.cs`, `Client/Core/EventApi.cs`, `Client/Core/ClientCoreConfig.cs` (modify); `Host` and `Client` as under "Scope"
- **Change in the host:**
  - `OrderLevelManagerApi` follows `OrderMailManagerApi` of the same folder with the base path `/api/order-level-manager` and only `MapPut("/settings", SaveSettings)`. It returns 400 through `TypedResults.Problem("The levels are required.", ...)` if `settings.Levels` is null or contains null, 422 with the `ErrorMessage` of the manager, otherwise 200.
  - `Program.cs`: call `OrderLevelManagerApi.RegisterEndpoints(app)` after the order mail.
  - `EventsApiHelper`: inject `IOrderLevelManager` after `IOrderMailManager` and send `Settings` with `SerializeC` as `SsEventNames.OrderLevelSettings` after the mail settings.
- **Change in the client:**
  - `EventApi`: a `ReplaySubject<OrderLevelSettings>(1)`, an entry with `ReadValue` in `streams` and the property, all like `OrderMailSettings`.
  - `OrderLevelManagerApi`: `Settings` comes from `events`; `SaveSettings` works like the one of `OrderMailManagerApi`, with `Bestellstufen` as name of the fallback error.
  - `ClientCoreConfig`: register `IOrderLevelManagerApi` with `api/order-level-manager` (no leading slash) and `IOrderLevelManager` as scoped, next to the order mail.
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CelloManager.UI.Hosting.Tests.csproj`
- **Expected:** 266 passed. UI tests still fail.

### [ ] Step 4: Create the view models

- **Files:** in `Src/CelloManager.UI`: `ViewModels/Foil/OrderLevelViewModel.cs`, `ViewModels/Foil/OrderLevelSettingsViewModel.cs` (create), `CelloManagerUI.cs` (modify)
- **Read first:** in the same folder `OrderMailSettingsViewModel.cs`, `CustomOrderViewModel.cs`, `CustomOrderPositionViewModel.cs`
- **`OrderLevelViewModel(int? minNeed, int? missing, bool isFixed, ErrorDispatcher errorDispatcher)`**, one row:
  - `bool IsFixed`; reactive `int? MinNeed`, `int? Missing`, `bool IsDuplicate`; `OrderLevel? ToLevel()`, null while a value is missing.
  - `[ObservableAsProperty]` `MinNeedError` and `MissingError`: null value `Bitte einen Wert eingeben.`; outside 1 to `OrderLevelSettings.MaxValue` `Der Wert muss zwischen 1 und 32766 liegen.` (limit from the constant). `MinNeedError` additionally depends on `IsDuplicate`: if the value itself is valid, `Diese Stufe gibt es schon.`
  - `[ObservableAsProperty] string RemoveLabel`: `Stufe ab Bedarf 3 entfernen`, without a value `Neue Stufe entfernen`.
- **`OrderLevelSettingsViewModel(ErrorDispatcher errorDispatcher, IOrderLevelManager orderLevelManager)`:** follows `OrderMailSettingsViewModel`, including `IsLoaded`, `Message`, `Rejection` and the field `_loaded`. Register it in `CelloManagerUI.Register` before `OrderMailSettingsViewModel`.

  | Member | Behavior |
  | --- | --- |
  | `ImmutableList<OrderLevelViewModel> Levels` | Reactive with private setter, starts empty |
  | `private IObservable<ImmutableList<OrderLevelViewModel>> ChangedLevels()` | Emits the list whenever it or a `MinNeed` or `Missing` of a row changes; same construction as `CustomOrderViewModel.ChangedPositions` |
  | Subscription to `ChangedLevels()` | Sets `Message` to null and `IsDuplicate` of every row: true if the row is not fixed, has a value and another row has the same |
  | `AddCommand` | Enabled if `IsLoaded` and fewer than `MaxLevels` rows; appends an empty row that is not fixed |
  | `RemoveCommand` (parameter: the row) | Removes the row from `Levels` first and then disposes it |
  | `EnterDefaultsCommand` | Enabled if `IsLoaded`; shows `OrderLevelSettings.Default` and leaves `_loaded` unchanged |
  | `SaveCommand` | Enabled if `IsLoaded`, all rows are filled and `FindProblem()` of the input is null. Clears `Rejection`, sorts `Levels` by `MinNeed` (same row objects), saves. A returned error goes to `Rejection`. Success sets `_loaded` to the sent settings, then `Message` to `Die Bestellstufen wurden gespeichert.` Exceptions go to `ErrorDispatcher.Send` |
  | `Show(OrderLevelSettings settings)` (private) | Replaces `Levels` by new rows, fixed if `MinNeed` is 1, and then disposes the previous rows |
  | `Dispose(bool disposing)` | After the base call disposes all rows, like `CustomOrderViewModel` |

- **Critical code:**
  ```csharp
  // Another browser may save at any time, which must not discard what is being typed here.
  private void Receive(OrderLevelSettings settings)
  {
      if(_loaded is not null && ReadInput() != _loaded || settings == _loaded)
      {
          return;
      }

      _loaded = settings;
      Show(settings);
      IsLoaded = true;
  }

  // Null while a field is empty.
  private OrderLevelSettings? ReadInput()
  {
      ImmutableList<OrderLevel?> levels = [.. Levels.Select(level => level.ToLevel())];
      return levels.Contains(null) ? null : new OrderLevelSettings(levels!);
  }
  ```
- **Do not:** use `[ObservableAsProperty]` values or `IsDuplicate` to enable "Speichern" (they may lag behind; use `ReadInput()` and `FindProblem()`), or register `OrderLevelViewModel`. `.Switch()` as an extension is ambiguous here; call `Observable.Switch(...)`.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj`
- **Expected:** builds; still exactly the 24 UI acceptance tests fail.

### [ ] Step 5: Show the frame in the options

- **Files:** in `Src/CelloManager.UI`: `Components/Foil/OrderLevelRow.razor`, `Components/Foil/OrderLevelSettingsPanel.razor` (create), `Pages/Options.razor`, `Pages/Options.razor.cs` (modify)
- **Read first:** `.claude/skills/flare-blazor/SKILL.md`, `Components/Foil/OrderMailSettingsPanel.razor`, `CustomOrderForm.razor`, `CustomOrderPositionField.razor`
- **`OrderLevelRow`** inherits `ReactiveComponentBase<OrderLevelViewModel>` and has the parameter `RenderFragment? RemoveContent`. The button is rendered inside the row, because its label changes with the value and only the row notices that.
- **Critical code:**
  ```razor
  <FlareStack Row StretchFirst>
      <FlareStack Row StretchItems Align="FlareAlignItems.End">
          <FlareNumericField TValue="int?" Label="Ab Bedarf" Required Immediate SelectAllOnFocus Disabled="ViewModel.IsFixed"
                             @bind-Value="ViewModel.MinNeed" ErrorText="@ViewModel.MinNeedError"/>
          <FlareNumericField TValue="int?" Label="Bestellen ab fehlenden" Required Immediate SelectAllOnFocus
                             @bind-Value="ViewModel.Missing" ErrorText="@ViewModel.MissingError"/>
      </FlareStack>
      @RemoveContent
  </FlareStack>
  ```
- **`OrderLevelSettingsPanel`** inherits `ReactiveInjectableComponentBase<OrderLevelSettingsViewModel>` and shows in a `FlareStack`, from top to bottom:
  1. heading `Bestellstufen` (`TypographyScale.TitleMedium`);
  2. text (`TypographyScale.BodySmall`): `Es gilt die Stufe mit dem höchsten „Ab Bedarf“, das die benötigte Menge nicht übersteigt. Bestellt wird, sobald mindestens so viele Rollen fehlen oder keine mehr vorhanden oder bestellt ist.`;
  3. per row an `OrderLevelRow` with `@key="level"`. Its `RemoveContent` is a `CommandHelper` with `RemoveCommand` and `CommandParameter="level"` around a `FlareIconButton` (`FlareIcons.Delete`, `Tooltip="Entfernen"`, `AriaLabel="@level.RemoveLabel"`). For the fixed row it is instead `<FlareIconButton Icon="FlareIcons.Delete" Disabled Style="visibility: hidden" aria-hidden="true"/>`, which keeps the fields of all rows equally wide; say so in a comment. `FlareIcons` needs `@using Flare.Icons`;
  4. in a `FlareStack Row` the button `Stufe hinzufügen` (`Tonal`);
  5. `Rejection` and `Message` as in `OrderMailSettingsPanel`;
  6. in a `FlareStack Row Wrap` the buttons `Speichern` (`Filled`) and `Standardwerte` (`Text`, `EnterDefaultsCommand`).
- **Change in `Options`:** in the tab "Cello Manager", before the existing frame, a second `FlarePaper` with the same parameters, `<OrderLevelSettingsPanel/>` as content and `Style="@UpperFrameStyle"`. In the code-behind: `private const string UpperFrameStyle = $"{FrameStyle}; margin-block-end: 1rem";` with a short summary.
- **Do not:** wrap the two frames in another element (the tests look for them directly in the tab, and a `FlareStack` would shrink them), set `Margin` on `FlarePaper` (no effect), or use `Min` and `Max` on the numeric fields.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj`, then `dotnet build Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/CelloManager.UI.Hosting.csproj`
- **Expected:** 310 passed; build without errors and without `RZ10012`.

### [ ] Step 6: Update the documentation

- **Files:** `AGENTS.md`, `CHANGELOG.md`, `docs/service-specification.md`, `docs/features/app-layout.md` (modify)
- **Change:**
  - `AGENTS.md`: in the list of routes that the host exposes, add `/api/order-level-manager` after `/api/order-manager`.
  - `docs/service-specification.md`: in "Used ranges" add `9000 order levels` after `8000 PDF documents`. In the point about settings that apply to all clients, add that a settings record with a collection needs its own equality by content, as in `OrderLevelSettings`.
  - `docs/features/app-layout.md` (German), R10: the content of the tab "Cello Manager" becomes `[Bestellstufen](orders.md#bestellstufen), [Bestell-E-Mail](order-mail.md)`.
  - `CHANGELOG.md` (German): under `## [Unveröffentlicht]`, before `### Verbessert`, a section `### Neu` with one entry: in the options, tab „Cello Manager“, the „Bestellstufen“ set from how many missing rolls a foil is ordered, depending on its needed amount; they apply to all foils and browsers, and without a change everything is ordered as before.
- **Do not:** change `docs/features/orders.md`. Removing the marks is the task of the reviewer.
- **Run:** `git diff --stat -- AGENTS.md CHANGELOG.md docs`
- **Expected:** exactly these four files.

### [ ] Step 7: Verify everything

- **Run:** the four test commands, `git diff 249efc8fff2253a5d42ed6dc985f2f6230bbfbf7 -- Src/ColloManager.Services.Tests Src/CelloManager.Core.Tests Src/CelloManager.UI.Tests Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` and `git grep -n -e NotImplementedException -e CanSpoolOrderd -- Src/ColloManager.Services Src/CelloManager.Core/Logic Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`
- **Expected:** 79, 421 (6 skipped), 310 and 266 passed; the other two commands print nothing.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--DatabaseDirectory=C:\Temp\cello` and use an HTTP address other than `localhost`. Check once on the first visit (server) and once after a reload (WebAssembly).

1. "Bestellstufen" is a frame above "Bestell-E-Mail", equally wide and with a gap, in a wide window and at 375 px. The fields of a row are at the same height and equally wide in all rows, also the first one without a visible button.
2. The value "Ab Bedarf" of the first row cannot be changed. The Tab key reaches the other fields and the remove buttons, but not the hidden one of the first row.
3. A new row shows its missing values, a duplicate is marked at the field, "Speichern" is locked in both cases.
4. Save in one browser while the page "Folien" and the dialog "Eigene Bestellung" are open in a second one: "Bestellen" and "Bedarf übernehmen" change their state there without reloading.
5. Typing in one browser while another one saves keeps the input.
6. "Standardwerte" only fills in the form. At the end save the default values, so that the development database behaves as before.

An agent can perform all of them.

## Handover

Leave all changes uncommitted on `task/order-levels`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because an endpoint is added, and additionally:

- removes the marks `(approved)` in `docs/features/orders.md` (R1, R22 to R27, three error cases, the paragraph in "Daten") and replaces the old R1 with its table by the new one, whose words `sie entsprechen der Tabelle oben` are then dropped;
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Make the order levels configurable

The options set from how many missing rolls a foil is ordered,
depending on its needed amount. The levels apply to all foils and
browsers and are stored in the existing table of options. Without
stored levels everything is ordered as before.

A level that asks for more rolls than a foil needs orders it as soon as
nothing is left, so that no foil silently drops out. The levels are read
before the repository is locked, because its callback cannot wait.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [ ] R1, R22 to R27, the error cases and the storage: acceptance tests pass unchanged (steps 1 to 5)
- [ ] Existing behavior: all other tests give their baseline result (step 7)
- [ ] No stub and no `CanSpoolOrderd` left, no `RZ10012` (steps 5 and 7)
- [ ] Changelog and documentation updated, marks left to the reviewer (step 6)
- [ ] UI checks reported as open
