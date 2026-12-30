# Align the author text and show the total foil value in the app bar

- **Status:** ready
- **Implementer:** small local model (e.g. Qwen3.5-9B) or stronger. The planner compiled and tested the complete design in a temporary worktree (UI tests 24/24) and checked it in a browser at 1280, about 500 and 400 px.

## Goal

In the app bar, "By Dr. Pixel" stands at the far right. On the left, after the application name and the page title, the total value of all foils is shown in euros and updates live.

## Acceptance criteria

All tests are in `MainLayoutTests`.

| # | Criterion | Test |
|---|---|---|
| 1 | "By Dr. Pixel" stands alone in the trailing area of an app bar that fills the full width | `AuthorStandsAloneAtTheTrailingEdgeOfAFullWidthBar`, manual check 1 |
| 2 | The title area shows application name, page title and total, in this order and with a gap | `TitleAreaShowsApplicationPageAndTotalInThisOrder`, manual check 1 |
| 3 | The total has two decimals and a euro sign, also for 0 | `TotalIsFormattedAsEuro` (3 cases) |
| 4 | Nothing is shown before the first value arrives; later changes appear without a reload | `TotalIsHiddenUntilTheFirstValueArrivesAndFollowsChanges` |
| 5 | The page title still follows navigation | `PageTitleFollowsNavigation` |

## Scope

- **Create:** `NewUI/CelloManager.UI/ViewModels/FoilTotalValueViewModel.cs`, `NewUI/CelloManager.UI/Components/FoilTotalValue.razor`.
- **Modify:** `NewUI/CelloManager.UI/CelloManagerUI.cs`, `NewUI/CelloManager.UI/Layout/MainLayout.razor`.
- **Unchanged:** `Layout/MainLayout.cs`, `LayoutData`, `ObservableRenderer`, dashboard, API, event stream, price calculation, database.
- **Out of scope:** the unformatted "Wert" on the dashboard; a page for editing prices; a hint for foils without a price; a special layout for phones.

## Assumptions and blockers

- Cause of the alignment problem: `.flare-appbar` is a flex item of `.flare-layout-appbar` and has no `flex-grow`. It is only as wide as its content, so its trailing area ends in the middle of the page. `TextAlign.End` has no effect, because the text element is also only as wide as its content.
- Confirmed by the user: the price is per square meter. `ISpoolPriceManager.CompledPrice` already delivers the total: width in cm / 100 * length in m * price * stock, summed over all foils. The client receives it through the existing event stream.
- Confirmed by the user: foils that cannot be valued, for example without a price for their category, count as 0 without a hint.
- The number format follows `CultureInfo.CurrentCulture`, as in `FoilViewModel`. A German browser shows `2.310,00 €`, an English one `2,310.00 €`.
- Known limitation: on very narrow windows (400 px) the author text is pushed out of the visible area. At about 500 px everything is visible, with wrapped texts.
- No blockers.

## Rules for this task

- Do not start the host and do not open a real database (`%APPDATA%\Tauron\CelloManager`). The tests use in-memory data.
- Do not build `CelloManager.slnx`: `Test\ConsoleApp1` is known to be broken.
- Identifiers and comments in English, visible texts in German exactly as given here. Functions under 40 lines, four-space indentation, file-scoped namespaces, constructor injection.
- MVVM: formatting belongs in the view model, not in `.razor` files.
- Small models do not commit. Nobody pushes. Never commit anything from `plans/`.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/app-bar-total-value`; **base branch:** `UI_Rewrite`
- **Commit:** `1c02db27fa8e0bcb570da8f522e5c59a73aafdce`
- **Protected files:** `NewUI/CelloManager.UI.Tests/MainLayoutTests.cs`, `NewUI/CelloManager.UI.Tests/FakeSpoolPriceManager.cs`
- No stubs were needed: the tests use only existing types and the rendered layout.
- **Before the implementation:** all 7 cases of `MainLayoutTests` fail because the title area contains only "Cello Manager" and the trailing area also contains the page title. The 17 tests of `FoilsViewerTests` pass.

## Preflight

```powershell
git switch task/app-bar-total-value
git status --short
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
```

Expected:

- `git switch` succeeds and keeps the existing user changes.
- Exactly these user changes, which must stay untouched: `AD "CelloManager.sln - Kopie.DotSettings"`, `MM NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs`, `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`. Never run `git add`, `git restore` or `git stash`.
- 17 passed, 7 failed.

## Steps

### [ ] Step 1: Create the view model of the total value

- **File:** `NewUI/CelloManager.UI/ViewModels/FoilTotalValueViewModel.cs` (create)
- **Read first:** `NewUI/CelloManager.UI/ViewModels/FoilsViewerViewModel.cs`
- **Change:** `public sealed partial class FoilTotalValueViewModel : ViewModelBase` in namespace `CelloManager.UI.ViewModels`.
  - Usings: `System.Globalization`, `System.Reactive.Linq`, `ColloManager.Services`, `ColloManager.Services.Data`, `ColloManager.Services.Logic.Foil.SpoolPriceManager`, `ReactiveUI.SourceGenerators`.
  - Constructor `(ErrorDispatcher errorDispatcher, ISpoolPriceManager spoolPriceManager)`: passes `errorDispatcher` to the base class and contains the pipeline below.
  - `[ObservableAsProperty] public partial string TotalText { get; }`
  - `private static string FormatTotal(SpoolPrice total)`, see below.
- **Follow the pattern in:** `NewUI/CelloManager.UI/ViewModels/FoilsViewerViewModel.cs`, constructor
- **Critical code:**
  ```csharp
  _totalTextHelper = spoolPriceManager
                    .CompledPrice
                    .Select(FormatTotal)
                    .ToProperty(this, t => t.TotalText, initialValue: string.Empty)
                    .DisposeWith(CompositeDisposable);

  private static string FormatTotal(SpoolPrice total)
      => $"Gesamtwert: {total.Value.ToString("N2", CultureInfo.CurrentCulture)} €";
  ```
- **Do not:** use the format `"C"`. It would show the currency of the browser language instead of euros. Do not calculate the total from the foils; it already arrives finished.
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 7 acceptance tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 2: Register the view model

- **File:** `NewUI/CelloManager.UI/CelloManagerUI.cs` (modify)
- **Read first:** `Register`
- **Location:** `Register`, at the anchor `collection.AddScoped<FoilsViewerViewModel>();` (insert after)
- **Change:** add the line `collection.AddScoped<FoilTotalValueViewModel>();`
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 7 acceptance tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 3: Create the component

- **File:** `NewUI/CelloManager.UI/Components/FoilTotalValue.razor` (create)
- **Read first:** nothing
- **Change:** exactly this content
- **Critical code:**
  ```razor
  @inherits ReactiveInjectableComponentBase<FoilTotalValueViewModel>

  @if (!string.IsNullOrEmpty(ViewModel?.TotalText))
  {
      <FlareText Typo="TypographyScale.TitleMedium">@ViewModel.TotalText</FlareText>
  }
  ```
- **Do not:** add a `.razor.cs` file or declare a `ViewModel` parameter. The base class provides it.
- **Run:** `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`
- **Expected:** exit code 0, 0 errors. The 7 acceptance tests still fail.
- **If it fails:** follow the stop rules.

### [ ] Step 4: Rearrange the app bar

- **File:** `NewUI/CelloManager.UI/Layout/MainLayout.razor` (modify)
- **Read first:** the whole file
- **Location:** the element `FlareAppBar`, from the anchor `<FlareAppBar Title="Cello Manager">` up to and including `</FlareAppBar>` (replace this whole element)
- **Change:** the title area contains application name, page title and total in one row; the trailing area contains only the author text.
- **Critical code:**
  ```razor
  <FlareAppBar Style="flex: 1 1 auto">
      <TitleContent>
          <FlareStack Row Gap="FlareSpacing.Large">
              <FlareText Inherit Element="span">Cello Manager</FlareText>
              <ObservableRenderer Observable="@LayoutData?.PageTitleChanged" Context="subTitle">
                  <FlareText Typo="TypographyScale.HeadlineSmall">@subTitle</FlareText>
              </ObservableRenderer>
              <FoilTotalValue/>
          </FlareStack>
      </TitleContent>
      <Trailing>
          <FlareText>By Dr. Pixel</FlareText>
      </Trailing>
  </FlareAppBar>
  ```
- **Do not:** remove the `Style`; without it the bar is only as wide as its content. Do not put the author text or `<FoilTotalValue/>` inside `ObservableRenderer`. Do not change the surrounding `FlareLayoutAppBar`.
- **Run:** `dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj`
- **Expected:** 24 passed, 0 failed.
- **If it fails:** follow the stop rules.

## Verification and handoff

```powershell
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj
git diff 1c02db27fa8e0bcb570da8f522e5c59a73aafdce -- NewUI/CelloManager.UI.Tests
```

Expected: 24 tests passed; build with 0 errors; the last command prints nothing.

**Handover of a small model:** leave the changes uncommitted, report the changed files and check results, list the manual UI checks as open, and stop.

**Reviewer and other implementers:** follow "Final review" in `AGENTS.md`. The Git index holds unrelated user changes, so commit only explicit paths, with a trailer naming the implementing model:

```powershell
git add NewUI/CelloManager.UI/ViewModels/FoilTotalValueViewModel.cs NewUI/CelloManager.UI/Components/FoilTotalValue.razor
git commit -m "Show the total foil value and align the author in the app bar" -m "Co-Authored-By: <implementing model> <address>" -- NewUI/CelloManager.UI/ViewModels/FoilTotalValueViewModel.cs NewUI/CelloManager.UI/Components/FoilTotalValue.razor NewUI/CelloManager.UI/CelloManagerUI.cs NewUI/CelloManager.UI/Layout/MainLayout.razor
```

Then merge `task/app-bar-total-value` into `UI_Rewrite` and move this plan to `plans/done/`.

### Manual UI checks (user)

1. Wide window: "By Dr. Pixel" is at the far right; name, page title and total are on the left with a visible gap.
2. Switch between dashboard and foil page: the page title changes, the total stays.
3. Add or remove a spool of a category with a price: the total changes at once, also in a second browser window.
4. The total equals the "Wert" on the dashboard, apart from the formatting.
5. Window about 500 px wide: all texts are readable.

## Completion checklist

- [ ] Criteria 1 to 5: all 7 cases of `MainLayoutTests` pass
- [ ] `FoilsViewerTests` still pass (17), protected files are unchanged
- [ ] Manual checks 1 to 5 are reported as open
