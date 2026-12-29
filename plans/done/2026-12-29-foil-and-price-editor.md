# Foil and price editor

- **Status:** implemented, verified and merged. The manual UI checks are open.
- **Implementer:** stronger model required (reactive view models and new UI).
- **Goal:** The page `/editor` offers two separate areas, "Folien" and "Preise". Foils can be created, changed and deleted in one; the price and length per category can be changed in the other. Each area has its own view model, validation and save action.

## Decisions

- The user chose one page with two areas, not two pages. The route `/editor` and the single navigation entry "Editor" stay.
- The areas are two `FlareTab`s. `FlareTabs` is **not** `Lazy`, so both panels stay mounted and unsaved input survives switching.
- Prices belong to a category, not to a foil: `PriceDefinition(Id, Name, Price, Lenght)`, where `Name` is the category. The total is `width / 100 * length * amount * price`, so the units are €/m² and metres.
- Saving is explicit through a button. The legacy editor saved prices automatically after one second; this is not carried over.

## Acceptance criteria

1. `/editor` shows the tabs "Folien" and "Preise"; "Folien" is active first.
2. "Folien" lists all foils grouped by category, sorted like the foil viewer, and follows live changes. Without foils it shows an empty state, and "Neue Folie" still works.
3. Selecting a foil fills name, category, amount and needed amount. An unset needed amount is shown as an empty field.
4. Saving is disabled while the input is invalid:
   - the name is empty or does not start with a digit after normalization;
   - the category is empty after normalization;
   - the amount is missing or outside 0 to 32766;
   - the needed amount is outside 0 to 32766 (empty is allowed).
5. Creating or renaming to an existing name and category changes nothing, shows a message and keeps the input.
6. Saving an existing foil sends the foil **as it was when it was selected** as `old`, so stock bookings made in the meantime are kept.
7. Saving a foil that was deleted in the meantime does not recreate it. It shows a message and keeps the input.
8. Deleting requires confirmation in a dialog. Cancelling deletes nothing.
9. "Preise" offers all known categories. Selecting one loads its price and length; both fields are empty when no price is stored.
10. Saving a price requires a price from 0 to below 2147483647 and a length above 0 and below 32767. Decimals are allowed.
11. When the category is switched quickly, a late answer for the previous category never overwrites the current fields.
12. Saving in one area never sends or resets the input of the other.
13. A failed request is reported through `ErrorDispatcher`, keeps the input and can be repeated.

## Scope

All paths are below `NewUI\`.

| File | Change |
| --- | --- |
| `CelloManager.UI\ViewModels\FoilEditorViewModel.cs` | stub, implement |
| `CelloManager.UI\ViewModels\FoilEditorGroup.cs` | done |
| `CelloManager.UI\ViewModels\PriceEditorViewModel.cs` | stub, implement |
| `CelloManager.UI\Components\FoilEditorPanel.razor` | create |
| `CelloManager.UI\Components\PriceEditorPanel.razor` | create |
| `CelloManager.UI\Pages\FoilEditor.razor` | modify |
| `CelloManager.UI\Pages\FoilEditor.razor.cs` | modify |
| `CelloManager.UI\CelloManagerUI.cs` | modify |
| `CelloManager.UI.Tests\*` | done by the planner, protected |

**Unchanged:** Core, Services, the web host, the client proxies, the database and `MainLayout.razor`. The existing `ISpoolManager` and `ISpoolPriceManager` operations are sufficient.

**Out of scope:**

- deleting price definitions (no API exists; a price of 0 removes the value from the total);
- prices of categories without foils (no API lists them);
- live updates of prices changed by another client (the event stream only carries the total);
- import and export, and deleting a whole category as in the legacy editor.

## Confirmed facts

- `FoilEditor.razor` compiles to the class `FoilEditor`, but its code-behind declares `editor`. They are two unrelated classes, and the build reports CS8981 and MA0048.
- `SpoolManager.UpdateSpool` books `requested - old.Amount` onto the current stock. It recreates a missing spool on purpose, hence criteria 6 and 7.
- `UpdateSpool` turns a needed amount of 0 or less into `NotSet`; `CreateSpool` stores the value as given.
- `SpoolName`, `SpoolCategory` and `PriceName` remove disallowed characters before validating. Their implicit conversions and `From` throw on invalid input.
- After a reconnect the client clears its spool cache and refills it. A foil that disappears from `CurrentSpools` is therefore not necessarily deleted.
- `MainLayout.cs` already subscribes to `ErrorDispatcher.Errors`.
- Flare 0.74.3 contains `FlareTabs`, `FlareTextField`, `FlareNumericField<T>`, `FlareSelect<T>`, `FlareAlert`, `FlareDialog`, `FlareButton` and `FlareEmptyState`.
- `FlareNumericField` renders `<input type="number">`. Its HTML value is always invariant (`3.5`); the browser shows and accepts the comma. Do not set `Format`.
- `@bind-Value`, `Immediate`, `Required`, `ErrorText`, `HelperText` and `Suffix` on the fields, `Items` on `FlareSelect`, and `@bind-Visible`, `ChildContent` and `ActionsContent` on `FlareDialog` compile and work in the tests.
- `ViewModelBase` has a public `Dispose()` but does not implement `IDisposable`. The new view models therefore declare `IDisposable` themselves.
- Baseline on the task branch: 24 existing tests pass, 58 new tests fail, 82 in total.

## Blockers

None. The page and the navigation entry were committed in `2064d28`.

## Rules for this task

- UI is built from Flare components. Validation, sorting and formatting belong in the view models, not in `.razor` files.
- View models derive from `ViewModelBase` and dispose through `CompositeDisposable`. Commands are bound through `CommandHelper`.
- Everything must work over plain HTTP from another machine; use no API that needs a secure context.
- Use constructor injection. Keep functions under 40 lines. Code and comments are in English, UI texts in German.
- Never open the real databases, and do not start the host against them. Do not build `CelloManager.slnx`; it fails for an unrelated reason.
- Leave unrelated user changes untouched and out of the commit. Do not push.

## Acceptance tests

- **Base branch:** `UI_Rewrite`. **Task branch:** `task/foil-and-price-editor`.
- **Commit hash:** `672337659a54156691fa1ed0e4f12f69688a0da1`
- **Protected files** in `NewUI\CelloManager.UI.Tests`: `EditorTestContext.cs`, `FoilEditorTests.cs`, `PriceEditorTests.cs`, `FakeSpoolManager.cs`, `FakeSpoolPriceManager.cs`.
- **Command:** `dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj`
- **Failure before the implementation:** the view model tests fail with `NotImplementedException` in the constructor, the page tests because the page is empty or the view model is not registered.

| Test | Criterion |
| --- | --- |
| `ShowsFoilAndPriceAreas` | 1 |
| `ListsFoilsByCategoryAndFollowsChanges`, `ShowsHintButAllowsCreationWithoutFoils`, `ChangesFromOtherClientsKeepTheInput` | 2 |
| `SelectingAFoilFillsTheForm` | 3 |
| `InvalidFoilInputDisablesSaving`, `InvalidFieldsAreExplainedButEmptyOnesAreNot`, `SavingIsDisabledWithoutAnOpenForm` | 4 |
| `CreatingADuplicateKeepsTheInput`, `RenamingToAnExistingFoilKeepsTheInput`, `DuplicateMessageIsVisibleOnThePage`, `RejectedChangeKeepsTheInput` | 5 |
| `CreatingAFoilStoresTheInputAndClosesTheForm`, `RenamingMovesTheFoil` | goal |
| `SavingUsesTheFoilAsSelected` | 6 |
| `SavingADeletedFoilDoesNotRecreateIt` | 7 |
| `DeletingRequiresConfirmation`, `DeletingOnThePageAsksInADialog`, `OnlyExistingFoilsCanBeDeleted` | 8 |
| `OffersEveryCategoryOnceAndFollowsChanges`, `SelectingACategoryLoadsItsPrice`, `MissingPriceShowsEmptyFields`, `ReconnectKeepsTheInput` | 9 |
| `InvalidPriceInputDisablesSaving`, `SavingIsDisabledWhileLoading`, `SavingStoresThePriceOfTheSelectedCategory` | 10 |
| `LateAnswerOfThePreviousCategoryIsIgnored` | 11 |
| `SavingOneAreaKeepsTheInputOfTheOther` | 12 |
| `FailedFoilSaveCanBeRepeated`, `FailedDeletionKeepsTheForm`, `FailedPriceSaveCanBeRepeated`, `FailedLoadIsReportedAndOtherCategoriesStillLoad` | 13 |

## Preflight

```powershell
git branch --show-current
git status --short
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
```

Expected: `task/foil-and-price-editor`; 58 failed and 24 passed tests. Existing user changes that must stay untouched and uncommitted: `CelloManager.sln - Kopie.DotSettings`, `NewUI\CelloManager.Core\Logic\Foil\SpoolManager.cs` and `NewUI\CelloManager.UI.Host\CelloManager.UI.Host.csproj`. They are partly staged, so commit with explicit paths (`git commit -- <paths>`).

## Steps

Every step ends with a successful run of:

```powershell
dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj
```

### [x] Step 1: Join the page and its code-behind

- **File:** `NewUI\CelloManager.UI\Pages\FoilEditor.razor.cs` (modify)
- **Change:** Rename the class `editor` to `FoilEditor`. Keep it partial and derived from `ComponentBase`.
- **Expected:** CS8981 and the MA0048 warning for this file are gone.

### [x] Step 2: Create the group model

Done with the stubs: `FoilEditorGroup.cs`.

### [x] Step 3: Create the foil view model

- **File:** `NewUI\CelloManager.UI\ViewModels\FoilEditorViewModel.cs` (modify; replace the bodies of the stub, keep all signatures)
- **Follow the pattern in:** `FoilsViewerViewModel` for grouping, `FoilViewModel.Book` for error handling.
- **Constructor:** `(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager)`
- **State:**
  - `Groups`: from `CurrentSpools`, sorted with `ReadySpoolSorter.CategorySorter` and `ModelSorter`.
  - `Name`, `Category` (`string`), `Amount`, `NeedAmount` (`int?`).
  - `IsEditing`, `IsNew`, `IsDeleteDialogOpen` (`bool`), `Message` (`string?`), `SelectedId` (`EntityId?`, null for a new foil).
  - `NameError`, `CategoryError`, `AmountError`, `NeedAmountError` (`string?`), derived from the input. An empty field has no error text; it only disables saving.
  - a private `SpoolData? _original`, set only by `Select`.
- **Commands:**
  - `Select(ReadySpoolModel)`: stores `model.Data` in `_original` and fills the fields.
  - `New`: clears `_original` and the fields, amount 0.
  - `Cancel`: closes the form.
  - `Save`: enabled only while editing with valid input.
  - `RequestDelete`: opens the dialog; enabled only for an existing foil.
  - `CancelDelete`: closes the dialog and changes nothing else.
  - `ConfirmDelete`: closes the dialog, calls `Delete(_original)` and closes the form on success. When it returns false, show the rejected message.
- **Save, new foil:** call `ValidateName`; if it returns false, show the duplicate message and stop. Otherwise call `CreateSpool`. An empty needed amount or 0 is passed as `SpoolAmount.NotSet`.
- **Save, existing foil, in this order:**
  1. `Exist(_original.Name, _original.Category)`; if false, show the deleted message and stop.
  2. `ValidateModifyName` with `_original` and the new values; if false, show the duplicate message and stop.
  3. `UpdateSpool(_original, name, category, amount, needAmount)`.
- **Result:** close the form when the server returns true; when it returns false, show the rejected message and keep the input.
- **Messages:**
  - duplicate: `Eine Folie mit diesem Namen und dieser Kategorie existiert bereits.`
  - deleted: `Die Folie wurde inzwischen gelöscht.`
  - rejected: `Die Änderung wurde nicht übernommen.`
- **Do not:** replace `_original` when `CurrentSpools` changes; this would discard bookings by other clients. Do not close the form when the foil disappears; a reconnect clears the list briefly. Do not convert input implicitly; use `TryFrom`.

### [x] Step 4: Create the price view model

- **File:** `NewUI\CelloManager.UI\ViewModels\PriceEditorViewModel.cs` (modify; replace the bodies of the stub, keep all signatures)
- **Constructor:** `(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, ISpoolPriceManager spoolPriceManager)`
- **State:** `Categories` (`IReadOnlyList<string>`, from `KnowenCategorys`, sorted with `CategorySorter`), `SelectedCategory` (`string?`), `Price`, `Lenght` (`double?`), `PriceError`, `LenghtError`, `Message` (`string?`), `IsLoading` (`bool`).
- **Loading:** each change of `SelectedCategory` clears the fields and the message and calls `Find`. Project each selection to an inner observable and use `Switch`, so only the latest answer is applied. Catch errors inside the inner observable, otherwise the first failure ends loading for good.
- **Critical code:** calling `.Switch()` as an extension method is ambiguous (CS0121). `LoadPrice` returns the inner observable including its error handling:
  ```csharp
  Observable.Switch(this.WhenAnyValue(m => m.SelectedCategory).Select(LoadPrice))
  ```
- **Save:** enabled only with a selected category, valid input and no running load. Calls `Update(PriceDefinition.New(...))` and then sets the message `Der Preis wurde gespeichert.`
- **Do not:** clear `SelectedCategory` or the fields when `Categories` becomes empty; a reconnect clears it briefly.

### [x] Step 5: Register the view models

- **File:** `NewUI\CelloManager.UI\CelloManagerUI.cs` (modify)
- **Location:** insert after `collection.AddScoped<FoilTotalValueViewModel>();`
- **Change:** register `FoilEditorViewModel` and `PriceEditorViewModel` as scoped.

### [x] Step 6: Create the foil panel

- **File:** `NewUI\CelloManager.UI\Components\FoilEditorPanel.razor` (create)
- **Follow the pattern in:** `FoilTotalValue.razor` for the base class, `FoilCard.razor` for commands.
- **Layout:** a wrapping `FlareStack` row with the list on the left and the form on the right; on narrow screens the form moves below.
- **List:** button "Neue Folie", then one heading per group with one `FlareButton` per foil. The selected foil is highlighted through `Selected`. `FlareEmptyState` without foils.
- **Form:** `FlareTextField` "Name" and "Kategorie", `FlareNumericField` "Anzahl" and "Benötigt", each showing its error through `ErrorText`. The category has the helper text "Nur Buchstaben und Ziffern". Buttons "Speichern", "Abbrechen" and, for existing foils, "Löschen". `Message` appears in a `FlareAlert`.
- **Dialog:** `FlareDialog` "Folie löschen?" with the foil's name and category and the buttons "Abbrechen" and "Löschen".

### [x] Step 7: Create the price panel

- **File:** `NewUI\CelloManager.UI\Components\PriceEditorPanel.razor` (create)
- **Change:** `FlareSelect` "Kategorie", `FlareNumericField` "Preis" with suffix "€/m²" and "Länge" with suffix "m", button "Speichern", and `Message` in a `FlareAlert`. Fields are disabled without a category and while loading. `FlareEmptyState` when there are no categories and none is selected.

### [x] Step 8: Assemble the page

- **File:** `NewUI\CelloManager.UI\Pages\FoilEditor.razor` (modify)
- **Change:** keep `@page "/editor"`; add `<InAppPageTitle Title="Folien Editor"/>` and `FlareTabs` with the tabs "Folien" (`FoilEditorPanel`) and "Preise" (`PriceEditorPanel`).
- **Do not:** set `Lazy`.
- **Run:** the acceptance test command.
- **Expected:** 82 of 82 tests pass.

## Final verification

```powershell
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj
git diff 672337659a54156691fa1ed0e4f12f69688a0da1 -- NewUI/CelloManager.UI.Tests
```

The tests pass, the build succeeds and the diff is empty. Then follow "Final review" in `AGENTS.md`.

## Manual UI checks for the user

1. Create, rename and delete a foil: the list and the page "Folien" follow immediately.
2. Change a price: "Gesamtwert" in the app bar changes.
3. Enter values in both areas and switch tabs: nothing is lost.
4. Enter decimals with a comma: they are accepted and shown correctly.
5. Operate the page by keyboard only; Esc closes the delete dialog.
6. Check a phone width and a desktop width, from another machine over HTTP.

## Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.
