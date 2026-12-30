# Show foils as cards per category

- **Status:** ready
- **Implementer:** small local model (e.g. Qwen3.5-9B) or stronger. The planner compiled and tested the complete design in a temporary worktree (UI 17/17, Core 69/69, Services 25/25, Hosting 84/84) and checked it in a browser.

## Goal

The page `/cellomanager` shows one tab per foil category. Each tab shows one card per foil with name, amount, needed amount and two buttons that add or remove one spool within the limits 0 and 1000.

## Acceptance criteria

UI tests are in `FoilsViewerTests`, server tests in `SpoolStockLimitTests`.

| # | Criterion | Test |
|---|---|---|
| 1 | One tab per category, sorted by name | `ShowsOneSortedTabPerCategory` |
| 2 | Only the cards of the selected category are rendered, sorted by `ReadySpoolSorter.ModelSorter` (70 before 50) | `ShowsOnlyTheFoilsOfTheSelectedCategory` |
| 3 | The cards fill the available width in equal columns | `DistributesTheCardsInAFillingGrid`, manual check |
| 4 | A card shows name, `Anzahl: 3` and `Benötigt: 5`; without a needed amount `Benötigt: –` | `ShowsNameAmountAndNeededAmount` |
| 5 | Remove is disabled at 0; add is disabled from 1000 on, also for a stock of 1200 | `ButtonsRespectTheLimits` |
| 6 | A click books one spool and the card and buttons update | `AddingUpToTheLimitUpdatesTheCard`, `RemovingTheLastSpoolUpdatesTheCard` |
| 7 | The server enforces the same limits, because a client may show an outdated amount | `IncrementStopsAtTheLimit`, `DecrementStopsAtZero` |
| 8 | A failed booking is reported through `ErrorDispatcher` and can be repeated | `FailedBookingIsReportedAndCanBeRepeated` |
| 9 | Changes made by other clients appear without a reload | `ChangesFromOtherClientsAreShown` |
| 10 | The selected category survives a reconnect; if it disappears, another one is shown | `SelectedCategorySurvivesAReconnect`, `RemovingTheSelectedCategoryShowsAnotherOne` |
| 11 | Without foils a hint is shown | `ShowsHintWithoutFoils` |

## Scope

- **Modify:** `NewUI/ColloManager.Services/Data/SpoolAmount.cs`, `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs`, `NewUI/CelloManager.UI/CelloManagerUI.cs`, `NewUI/CelloManager.UI/Pages/FoilsViewer.razor`.
- **Create:** `FoilViewModel.cs`, `FoilCategoryModel.cs` and `FoilsViewerViewModel.cs` in `NewUI/CelloManager.UI/ViewModels/`; `NewUI/CelloManager.UI/Components/FoilCard.razor`.
- **Unchanged:** `ISpoolManager`, `ReadySpoolModel`, API endpoints, client proxies, event stream, database, `CommandHelper`, `Pages/FoilsViewer.cs`. The endpoints `/increment` and `/decrement` and the live updates already exist.
- **Out of scope:** editing, creating or deleting foils; limits for imports, `UpdateSpool` and order completion, which may still store more than 1000.

## Assumptions and blockers

- Confirmed by the user: the upper limit is 1000, as in the old Avalonia view. A higher stock is kept; only adding is blocked. The lower limit 0 follows from `SpoolAmount`.
- Design decision: "evenly distributed over the visible area" means equal columns over the full width. More rows than fit make the page scroll.
- The client cannot distinguish "still loading" from "no foils", so both show the same hint.
- No blockers.

## Rules for this task

- Do not start the host and do not open a real database (`%APPDATA%\Tauron\CelloManager`). The tests use in-memory data.
- Do not build `CelloManager.slnx`: `Test\ConsoleApp1` is known to be broken.
- Identifiers and comments in English, visible UI texts in German exactly as given here. Functions under 40 lines, four-space indentation, file-scoped namespaces, constructor injection.
- MVVM: sorting, grouping, formatting and limits belong in the view model or domain type, not in `.razor` files.
- The application runs over plain HTTP. Do not use browser features that need HTTPS.
- Small models do not commit. Nobody pushes. Never commit anything from `plans/`.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/foil-viewer-cards`; **base branch:** `UI_Rewrite`
- **Commit:** `48d5dbaede12bd54c01367c62f9b85631c622538`
- **Protected files:** `NewUI/CelloManager.Core.Tests/SpoolStockLimitTests.cs` and all files in `NewUI/CelloManager.UI.Tests/`
- No stubs were needed: the tests use only existing types and the rendered page.
- **Before the implementation:** all 17 UI tests fail because tabs, cards, buttons and the hint are missing. In Core exactly `IncrementStopsAtTheLimit` with 1000, 1200 and 32766 fails. The other five cases of `SpoolStockLimitTests` already pass and are regression guards.

## Preflight

```powershell
git branch --show-current
git status --short
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
```

Expected:

- Branch `task/foil-viewer-cards`.
- Exactly these existing user changes: `AD "CelloManager.sln - Kopie.DotSettings"`, `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`, `MM NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs`, ` M NewUI/CelloManager.UI/Pages/FoilsViewer.razor`. Leave the first two untouched. Never run `git add`, `git restore` or `git stash`. Edit the working copies of the last two as they are.
- Core: 66 passed, 3 failed. UI: 0 passed, 17 failed (about 10 seconds).

## Steps

### [ ] Step 1: Define the stock limits

- **File:** `NewUI/ColloManager.Services/Data/SpoolAmount.cs` (modify)
- **Read first:** the whole file
- **Location:** struct `SpoolAmount`, at the anchor `public static int To(SpoolAmount? value)` (insert before)
- **Change:** add `public const int MaxStock = 1000;` and two get-only `bool` properties. `CanIncrement` is true when `Value` is at least 0 and less than `MaxStock`. `CanDecrement` is true when `Value` is greater than 0. Add a `<summary>` to `MaxStock`: the highest stock that adding single spools may reach; imports and deliveries may exceed it.
- **Do not:** change `Validate` or `NormalizeInput`. Imports and orders may store more than 1000.
- **Run:** `dotnet build .\NewUI\ColloManager.Services\ColloManager.Services.csproj`
- **Expected:** exit code 0, 0 errors. No acceptance test changes its result yet.
- **If it fails:** follow the stop rules.

### [ ] Step 2: Enforce the limits on the server

- **File:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (modify)
- **Read first:** `RunDecrement`, `RunIncrement`
- **Location:** two replacements of exactly the quoted text
  1. replace `current.Value.Amount > 0 ?` with `current.Value.Amount.CanDecrement ?`
  2. replace `current.Value.Amount >= 0 ?` with `current.Value.Amount.CanIncrement ?`
- **Change:** nothing else in these lines or in the file.
- **Do not:** check the amount of the parameter `model`. It comes from the client and may be outdated; only `current` is reliable.
- **Run:** `dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj`
- **Expected:** 69 passed, 0 failed. The 17 UI tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 3: Create the view model of one foil

- **File:** `NewUI/CelloManager.UI/ViewModels/FoilViewModel.cs` (create)
- **Read first:** `NewUI/CelloManager.UI/ViewModels/ViewModelBase.cs`, `DashboardViewModel.cs` in the same folder, `NewUI/ColloManager.Services/Logic/Foil/SpoolManager/ReadySpoolModel.cs`
- **Change:** `public sealed partial class FoilViewModel : ViewModelBase` in namespace `CelloManager.UI.ViewModels`.
  - Usings: `System.Globalization`, `System.Reactive.Linq`, `ColloManager.Services`, `ColloManager.Services.Data`, `ColloManager.Services.Logic.Foil.SpoolManager`, `ReactiveUI.Reactive`, `ReactiveUI.SourceGenerators`.
  - Constructor `(ReadySpoolModel model, ErrorDispatcher errorDispatcher)`: passes `errorDispatcher` to the base class, sets `Model = model`, then adds both generated commands to `CompositeDisposable`.
  - `public ReadySpoolModel Model` with a private setter that stores the value and sets `Amount` and `NeedAmountText`.
  - `public string Name`, get-only, returns `Model.Name.Value`.
  - `[Reactive] public partial SpoolAmount Amount { get; private set; }`
  - `[Reactive] public partial string NeedAmountText { get; private set; } = string.Empty;` It holds the needed amount as text, or `–` (en dash, U+2013) when `NeedAmountSet` is false.
  - `public void Update(ReadySpoolModel model)` sets `Model`.
  - `Increment` and `Decrement` as reactive commands, and the helper `Book`.
- **Critical code:**
  ```csharp
  // in the constructor, after Model = model
  _ = IncrementCommand.DisposeWith(CompositeDisposable);
  _ = DecrementCommand.DisposeWith(CompositeDisposable);

  public ReadySpoolModel Model
  {
      get;
      private set
      {
          field = value;
          Amount = value.Amount;
          NeedAmountText = value.NeedAmountSet ? value.NeedAmount.Value.ToString(CultureInfo.CurrentCulture) : "–";
      }
  }

  [ReactiveCommand(CanExecute = nameof(CanIncrement))]
  private Task Increment() => Book(() => Model.RunIncrement());

  [ReactiveCommand(CanExecute = nameof(CanDecrement))]
  private Task Decrement() => Book(() => Model.RunDecrement());

  private IObservable<bool> CanIncrement() => this.WhenAnyValue(m => m.Amount).Select(amount => amount.CanIncrement);

  private IObservable<bool> CanDecrement() => this.WhenAnyValue(m => m.Amount).Select(amount => amount.CanDecrement);

  // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
  private async Task Book(Func<IObservable<System.Reactive.Unit>> booking)
  {
      try
      {
          await booking();
      }
      catch (Exception error)
      {
          ErrorDispatcher.Send(error);
      }
  }
  ```
- **Do not:** change `Amount` in `Increment` or `Decrement`. The new amount arrives through the event stream and `Update`.
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 17 UI tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 4: Create the category model

- **File:** `NewUI/CelloManager.UI/ViewModels/FoilCategoryModel.cs` (create)
- **Read first:** nothing
- **Change:** in namespace `CelloManager.UI.ViewModels`, one type: `public sealed record FoilCategoryModel(string Name, IReadOnlyList<FoilViewModel> Foils);`
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 17 UI tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 5: Create the view model of the page

- **File:** `NewUI/CelloManager.UI/ViewModels/FoilsViewerViewModel.cs` (create)
- **Read first:** `NewUI/CelloManager.UI/ViewModels/DashboardViewModel.cs`, `NewUI/ColloManager.Services/ReadySpoolSorter.cs`
- **Change:** `public sealed partial class FoilsViewerViewModel : ViewModelBase` in namespace `CelloManager.UI.ViewModels`.
  - Usings: `System.Reactive.Linq`, `ColloManager.Services`, `ColloManager.Services.Logic.Foil.SpoolManager`, `DynamicData`, `ReactiveUI.Reactive`, `ReactiveUI.SourceGenerators`.
  - Constructor `(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager)` with the pipeline below.
  - `[ObservableAsProperty] public partial IReadOnlyList<FoilCategoryModel> Categories { get; }`
  - `[Reactive] public partial string? SelectedCategory { get; set; }`
  - `private static IReadOnlyList<FoilCategoryModel> GroupByCategory(IReadOnlyCollection<FoilViewModel> foils)`: groups by `foil.Model.Category`, orders the groups by their key with `ReadySpoolSorter.CategorySorter`, and creates one `FoilCategoryModel` per group with `group.Key.Value` as name and its foils ordered by `foil.Model` with `ReadySpoolSorter.ModelSorter`.
- **Critical code:**
  ```csharp
  _categoriesHelper = spoolManager
                     .CurrentSpools
                     .TransformWithInlineUpdate(model => new FoilViewModel(model, errorDispatcher), (foil, model) => foil.Update(model))
                     .DisposeMany()
                     .ToCollection()
                     .Select(GroupByCategory)
                     .ToProperty(this, t => t.Categories, initialValue: [])
                     .DisposeWith(CompositeDisposable);
  ```
- **Do not:** replace `TransformWithInlineUpdate` with `Transform`. That would create a new view model for every booking and dispose the one whose command is still running.
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 17 UI tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 6: Register the view model

- **File:** `NewUI/CelloManager.UI/CelloManagerUI.cs` (modify)
- **Read first:** `Register`
- **Location:** `Register`, at the anchor `collection.AddScoped<DashboardViewModel>();` (insert after)
- **Change:** add the line `collection.AddScoped<FoilsViewerViewModel>();`
- **Do not:** register `FoilViewModel`. The page view model creates and disposes these objects.
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 17 UI tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 7: Create the card component

- **File:** `NewUI/CelloManager.UI/Components/FoilCard.razor` (create)
- **Read first:** `NewUI/CelloManager.UI/Pages/Dashboard.razor`
- **Change:** start with `@using Flare.Icons` and `@inherits ReactiveComponentBase<FoilViewModel>`. The base class already has the parameter `ViewModel`. Render only if `ViewModel is not null`: a `FlareCard` with `Elevation="1"` and `Variant="CardVariant.Elevated"` that contains, in this order:
  1. `FlareCardHeader` with `Title="@ViewModel.Name"`.
  2. `FlareCardContent` with two `FlareText` elements: `Anzahl: @ViewModel.Amount.Value` and `Benötigt: @ViewModel.NeedAmountText`.
  3. `FlareCardActions` with two `CommandHelper` elements, first `DecrementCommand`, then `IncrementCommand`, each with `Context="cParam"` and one `FlareIconButton`. Bind `OnClick="cParam.OnExecute"` and `Disabled="cParam.IsDisabled"`.
     - Remove: `Variant="ButtonVariant.Outlined"`, `Icon="FlareIcons.Remove"`, `Tooltip="Rolle entfernen"`.
     - Add: `Variant="ButtonVariant.Tonal"`, `Icon="FlareIcons.Add"`, `Tooltip="Rolle hinzufügen"`.
- **Follow the pattern in:** `NewUI/CelloManager.UI/Pages/Dashboard.razor`, the `FlareCardActions` block
- **Critical code:** the tests find the buttons by these exact labels
  ```razor
  AriaLabel="@($"Rolle von {ViewModel.Name} entfernen")"
  AriaLabel="@($"Rolle zu {ViewModel.Name} hinzufügen")"
  ```
- **Do not:** add a `.razor.cs` file or declare a `ViewModel` parameter.
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 17 UI tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 8: Show the tabs and cards on the page

- **File:** `NewUI/CelloManager.UI/Pages/FoilsViewer.razor` (modify)
- **Read first:** the whole file (route and title only)
- **Location:** two insertions
  1. at the anchor `@page "/cellomanager"` insert directly after it, on its own line: `@inherits ReactiveInjectableComponentBase<FoilsViewerViewModel>`
  2. at the anchor `<InAppPageTitle Title="Cello Folien"/>` insert the critical code after it, separated by an empty line
- **Change:** show the tabs if there are categories, otherwise the hint. Keep the existing route and title.
- **Critical code:**
  ```razor
  @if (ViewModel is { Categories.Count: > 0 })
  {
      <FlareTabs Lazy @bind-ActiveKey="ViewModel.SelectedCategory">
          @foreach (FoilCategoryModel category in ViewModel.Categories)
          {
              <FlareTab @key="category.Name" Key="@category.Name" Label="@category.Name">
                  <FlareGrid MinColumnWidth="14rem" AutoFit Gap="FlareSpacing.Large">
                      @foreach (FoilViewModel foil in category.Foils)
                      {
                          <FoilCard @key="foil" ViewModel="foil"/>
                      }
                  </FlareGrid>
              </FlareTab>
          }
      </FlareTabs>
  }
  else
  {
      <FlareEmptyState Title="Keine Folien vorhanden" Description="Sobald Folien verfügbar sind, werden sie hier angezeigt."/>
  }
  ```
- **Do not:** remove `Lazy`, `@key` or `Key`. They keep inactive categories out of the page and preserve the selection.
- **Run:** `dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj`
- **Expected:** 17 passed, 0 failed.
- **If it fails:** follow the stop rules.

## Verification and handoff

```powershell
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
git diff 48d5dbaede12bd54c01367c62f9b85631c622538 -- NewUI/CelloManager.UI.Tests NewUI/CelloManager.Core.Tests/SpoolStockLimitTests.cs
```

Expected: 17, 69, 25 and 84 tests passed, none failed; the last command prints nothing.

**Handover of a small model:** leave the changes uncommitted, report the changed files and check results, list the manual UI checks as open, and stop.

**Reviewer:** follow "Final review" in `AGENTS.md`. The Git index holds unrelated user changes, including an older version of `SpoolManager.cs`. Therefore commit with explicit paths (`git add` only the four new files, then `git commit -- <the eight files from the scope>`), merge `task/foil-viewer-cards` into `UI_Rewrite` and move this plan to `plans/done/`.

### Manual UI checks (user)

1. Dashboard, "Anzeigen": the foil page opens and shows one tab per category.
2. Wide window: cards form equal columns over the full width. Narrow window (about 400 px): one column, no horizontal scrolling of the cards.
3. A category with a single foil: its card takes the full width.
4. Add and remove a spool: the amount changes at once, also in a second browser window.
5. Amount 0: remove is disabled. Amount 1000: add is disabled.
6. Keyboard: arrow keys switch between tabs, Tab reaches the buttons, Enter or Space triggers them.
7. Server stopped, click add: an error message appears and the page stays usable.

## Completion checklist

- [ ] Criteria 1, 2, 4, 5, 6, 8, 9, 10, 11: `FoilsViewerTests` pass
- [ ] Criterion 3: `DistributesTheCardsInAFillingGrid` passes; manual checks 2 and 3 are reported as open
- [ ] Criterion 7: `SpoolStockLimitTests` pass
- [ ] Existing tests give their baseline result, protected files are unchanged
