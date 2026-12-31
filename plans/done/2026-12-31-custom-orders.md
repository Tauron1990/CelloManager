# Custom orders

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because every step follows a pattern in the repository and the only critical parts, reading under the lock and combining the amounts of a changing list, are given as code that was compiled and tested against the acceptance tests.
- **Goal:** On the page "Bestellungen" the user puts together an order of chosen foils and amounts, including foils that do not exist yet, and can take over the calculated need as a starting point.
- **Specification:** [docs/features/orders.md](../../docs/features/orders.md) R4 and R14 to R21, the error cases marked `(approved)` and the paragraph after R21; [docs/features/order-mail.md](../../docs/features/order-mail.md) R9 `(approved)`

## Acceptance criteria

`UI`, `Core`, `Api` and `Json` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R4 | The rule that a need is ordered only once applies to the calculated order. A custom order always contains exactly the entered amounts | Core `CustomOrderContainsExactlyTheEnteredAmounts`, `CustomOrderIsPossibleWithoutAnyNeedAndMoreThanOnce`; existing `OrderCompletionTests` |
| R14 | "Eigene Bestellung" is always on the page "Bestellungen", also without open orders, and opens an empty dialog. "Bestellen" on the page "Folien" is unchanged | UI `ButtonOpensAnEmptyDialogWithAndWithoutOrders`, `CancelOrdersNothingAndDiscardsTheInput`; existing `PlaceOrderTests` |
| R15 | A position is a foil and an amount. The foil is chosen from a searchable list or entered with name and category through "Neue Folie eingeben", with the rules of the foil editor | UI `KnownFoilsAreOfferedSortedPerCategoryAndCanBeSearched`, `KnownAndNewFoilsAreOrderedAsEntered`, `NewFoilFollowsTheRulesOfTheEditor`; Core `FoilsWithOtherSpellingAreDifferent` |
| R16 | Every amount is required and an integer from 1 to 32766. Adding a listed foil again adds the amounts. If the sum exceeds 32766, a message appears and nothing changes | UI `InvalidAmountCannotBeAdded`, `AddingAFoilAgainAddsTheAmounts`, `SumAboveTheLimitChangesNothing`; Core `InvalidPositionsAreRejected`; Api `InvalidPositions_ReturnBadRequestAndOrderNothing` |
| R17 | Amounts in the list can be changed and positions removed. Foils that are not in stock are marked "neu"; the mark follows changes of other browsers | UI `InvalidAmountInTheListBlocksTheOrder`, `RemovedPositionIsNotOrderedAndNoLongerBlocks`, `MarkForNewFoilsFollowsOtherClients` |
| R18 | "Bedarf übernehmen" adds everything that is missing according to R1 and R2. Listed foils keep their amount. The button is active only if there is a need | UI `AdoptingTheNeed...`, `NeedThatWasOrderedElsewhereIsReported`, `FailedAdoptionIsReportedAndCanBeRepeated`; Core `MissingPositions...`; Api `ClientProxy_ReturnsTheMissingPositionsWithoutOrdering` |
| R19 | "Bestellen" is locked while the list is empty, an amount is invalid or a started input has not been added. A text points out the latter | UI `RemovingTheLastPositionBlocksTheOrder`, `StartedInputBlocksTheOrderAndIsPointedOut`, `ChangingTheKindOfInputDiscardsTheHiddenFields`, `OrderWaitsForTheAdoptedNeed` |
| R20 | Afterwards the order behaves like any other: card, mail, completion, renaming. Its amounts count as ordered (R1). A new foil is created only by the delivery (R12) | Core `CustomAmountsCountAsOrdered`, `DeliveryCreatesANewFoilAndRaisesAKnownOne`, `RenamedFoilIsRenamedInACustomOrder`; existing `OrdersPageTests` |
| R21, mail R9 | The switch "E-Mail danach öffnen" starts with the value of the option when the dialog opens and applies to this order only | UI `SwitchStartsWithTheOptionAndDecidesAboutTheMail` |
| Error: placing fails | Snackbar; dialog and input stay | UI `FailedOrderKeepsTheInputAndCanBeRepeated`; Core `FailedCustomOrderLeavesNothingAndCanBeRepeated` |
| Error: chosen foil is deleted or renamed | The position shows "neu" and is ordered under the entered name | UI `MarkForNewFoilsFollowsOtherClients`, `SelectedFoilThatDisappearsCanStillBeAddedAsNew` |
| Error: another browser orders the same need | No lock; the content of the dialog is ordered | Core `CustomOrderIsPossibleWithoutAnyNeedAndMoreThanOnce` |
| Error: mail fails | The order stays, the reason is reported | UI `FailedMailKeepsTheOrder` |
| Late answers | They change neither a reopened dialog nor its input | UI `LateAnswerDoesNotCloseTheReopenedDialog`, `LateNeedDoesNotAppearInTheReopenedDialog` |
| Empty page | The hint also names "Eigene Bestellung" | UI `EmptyPageMentionsBothWaysToOrder` |
| Contract | Both wire types work with the options of the client | Json |

## Scope

- **Modify:**
  - `Src/ColloManager.Services`: `Logic/Foil/Orders/OrderPosition.cs`, `SerializerContext.cs`
  - `Src/CelloManager.Core`: `Data/SpoolRepository.cs`, `Logic/Foil/OrderManager.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/OrderManagerApi.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core`: `IOrderManagerApi.cs`, `OrderManagerApi.cs`
  - `Src/CelloManager.UI`: `ViewModels/Foil/OrdersViewModel.cs`, `ViewModels/Foil/FoilEditorViewModel.cs` (only the two checks that move), `Pages/Orders.razor`
  - `docs/features/orders.md`, `docs/features/order-mail.md`, `CHANGELOG.md`
- **Create in `Src/CelloManager.UI`:** `ViewModels/Foil/FoilInput.cs`, `FoilOption.cs`, `CustomOrderPositionViewModel.cs`, `CustomOrderViewModel.cs`; `Components/Foil/CustomOrderDialog.razor`, `CustomOrderForm.razor`, `CustomOrderPositionField.razor`
- **Unchanged:** database, migrations, event stream, `FoilsViewerViewModel`, the rules of R1, `CelloManagerUI.Register` (the new view models are created with their data, like `DeliveryViewModel`), `README.md` (it does not describe ordering) and `docs/service-specification.md` (the path does not change).
- **Out of scope:** other articles than foils, notes, another order date, changing existing orders.

## Decisions, facts and assumptions

- **Facts:** `PendingOrder` already stores name, category and amount, and `SpoolRepository.ApplyCompletion` creates unknown foils, so no migration is needed. Foil identity is `SpoolData.CreateId(name, category)` on the normalized values; it distinguishes upper and lower case and trailing spaces in the name, as the editor does.
- On the first visit the user interface runs on the server and calls `OrderManager` **without the endpoint**. The check of the positions is therefore one shared method that endpoint and manager both use.
- An implicit conversion from `int` to `SpoolAmount` does not validate: 32767 and more become 32767, -1 passes. Check amounts explicitly.
- `CompleteOrder` changes foils and orders one after the other, so the need must be read under the same lock.
- Each opening of the dialog creates a new `CustomOrderViewModel`, like `CheckDelivery` does for deliveries. A late answer belongs to the old one and cannot affect the new one.
- **Assumption (detail not in the specification):** the hint about a started input has a button "Eingabe leeren", because the built-in clear button of `FlareSelect` has an English name and cannot be reached with the keyboard.
- **Assumption:** changing between a known and a new foil discards the fields that are hidden; the amount stays.
- **Assumption:** adding to a listed foil whose amount is invalid at that moment changes nothing and asks to correct it first.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, no threads, `ConfigureAwait(true)` in view models.
- MVVM: checks and derived values in the view model, commands through `CommandHelper`. Lists of orders are never changed after a command; they arrive through the stream.
- Flare parameters: use only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled.
- `docs/ideas.md` contains changes of the user. Do not edit, stage, reset or stash it.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/custom-orders`; **base branch:** `develop`
- **Commit:** `c1146904cf6d60fc1bdb318b2e946cb24afdc433`
- **Protected files:**
  - `Src/ColloManager.Services.Tests/CustomOrderSerializationTests.cs` (Json)
  - `Src/CelloManager.Core.Tests/CustomOrderTests.cs` (Core)
  - `Src/CelloManager.UI.Tests/CustomOrderTests.cs` (UI) and `Src/CelloManager.UI.Tests/FakeOrderManager.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CustomOrderApiTests.cs` (Api)
- **Command:** `dotnet test --project <project>`; add `--filter-class "*CustomOrder*"` for the acceptance tests alone.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests/ColloManager.Services.Tests.csproj` | 37 passed | 39, 2 failed | `NotSupportedException`: types not registered | 39 passed |
| `Src/CelloManager.Core.Tests/CelloManager.Core.Tests.csproj` | 287 passed | 306, 19 failed | `NotImplementedException` of the stubs, also where another exception is expected | 306 passed |
| `Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj` | 229 passed | 265, 36 failed | Button "Eigene Bestellung" or its mention not found | 265 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CelloManager.UI.Hosting.Tests.csproj` | 223 passed | 241, 18 failed | 404 instead of 400; `NotImplementedException` of the proxy | 241 passed |

There are no regression guards among them. The planner made all of them pass with a trial implementation in a temporary worktree, which has been removed.

## Preflight

1. `git branch --show-current` prints `task/custom-orders`.
2. `git status --short` prints only ` M docs/ideas.md`, the user's change.
3. `git diff c1146904cf6d60fc1bdb318b2e946cb24afdc433 -- Src` prints nothing.
4. The four test commands give the numbers in column "Now".

## Steps

### [x] Step 1: Complete the contract

- **Files:** `Src/ColloManager.Services/Logic/Foil/Orders/OrderPosition.cs` (modify), `Src/ColloManager.Services/SerializerContext.cs` (modify)
- **Change:** Give the record a body with `public const int MaxAmount = short.MaxValue - 1;` and `public static bool AreValid([NotNullWhen(true)] IReadOnlyCollection<OrderPosition?>? positions)`. It returns true only if the collection is not null and not empty, no entry is null, `Name?.Value` and `Category?.Value` of every entry are neither null nor empty, `Amount.IsInitialized()` holds and the value is between 1 and `MaxAmount`, and all ids from `SpoolData.CreateId(Name, Category)` are different. `NotNullWhen` needs `using System.Diagnostics.CodeAnalysis;`. Add a comment that missing JSON properties and the instances `Empty` and `NotSet` pass the deserialization. Register `PlaceCustomOrderRequest` and `ImmutableList<OrderPosition>` in `SerializerContext`, after `PendingOrder`.
- **Do not:** compare names yourself or read `Amount.Value` before `IsInitialized()`, which would throw.
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests/ColloManager.Services.Tests.csproj`
- **Expected:** 39 passed. Core, Api and UI acceptance tests still fail.

### [x] Step 2: Place custom orders and determine the need

- **Files:** `Src/CelloManager.Core/Data/SpoolRepository.cs` (modify), `Src/CelloManager.Core/Logic/Foil/OrderManager.cs` (modify)
- **Read first:** `SpoolRepository.TryAddOrder`, `SpoolRepository.AddOrder`, `PendingOrder.New`
- **Change in `SpoolRepository`:** add the method below after `TryAddOrder`. Its remarks say that the callback runs inside the mutation gate, must not call mutating methods and must not return a lazy sequence.
- **Critical code:**
  ```csharp
  public async Task<TResult> Read<TResult>(Func<IEnumerable<SpoolData>, IEnumerable<PendingOrder>, TResult> read)
  {
      await _mutationGate.WaitAsync().ConfigureAwait(false);
      try
      {
          return read(_spools.Items, _orders.Items);
      }
      finally
      {
          _mutationGate.Release();
      }
  }
  ```
- **Change in `OrderManager`:**
  - Extract from `CreateOrder` the calculation of `toOrder` into `private static ImmutableList<SpoolData> FindMissing(IEnumerable<SpoolData> spools, IEnumerable<PendingOrder> orders)` and the expression `sd.NeedAmount - sd.Amount` into `private static SpoolAmount GetMissingAmount(SpoolData spool)`. `CreateOrder` uses both and behaves as before.
  - `GetMissingPositions` returns `_repository.Read(...)` with one `OrderPosition` per foil of `FindMissing` and the amount of `GetMissingAmount`, as an `ImmutableList` that is complete when the callback returns.
  - `PlaceCustomOrder` is `async`. If `OrderPosition.AreValid(positions)` is false, it throws `ArgumentException` with the parameter name. Otherwise it creates the order with `PendingOrder.New` from `SpoolData.New(position.Name, position.Category, position.Amount, SpoolAmount.NotSet)` and `spool => spool.Amount`, stores it with `_repository.AddOrder`, logs `new EventId(3003, "CustomOrderPlaced")` as information with the number of positions and returns the order.
- **Do not:** change `CanSpoolOrderd` or `ValidateCanOrder`; do not use `TryAddOrder` for the custom order, because it depends on no existing state.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests/CelloManager.Core.Tests.csproj`
- **Expected:** 306 passed. Api and UI acceptance tests still fail.

### [x] Step 3: Connect server and client

- **Files:** `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/OrderManagerApi.cs`, `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/IOrderManagerApi.cs`, `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/OrderManagerApi.cs` (modify)
- **Change in the host:** `MapPost("/place-custom-order", PlaceCustomOrder)` and `MapGet("/missing-positions", GetMissingPositions)`. `PlaceCustomOrder` takes `[FromServices] IOrderManager` and `[FromBody] PlaceCustomOrderRequest` and returns `Task<Results<Ok<PendingOrder>, ProblemHttpResult>>`: 400 through `TypedResults.Problem` with an English text if `OrderPosition.AreValid(request.Positions)` is false, otherwise the placed order. `GetMissingPositions` returns the list of the manager.
- **Change in the client:** `[Post("/place-custom-order")] Task<PendingOrder> PlaceCustomOrder([Body] PlaceCustomOrderRequest request)` and `[Get("/missing-positions")] Task<ImmutableList<OrderPosition>> GetMissingPositions()`. The proxy replaces its two stubs by these calls and lets every exception pass.
- **Follow the pattern in:** the methods `CompledOrder` of the same files
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CelloManager.UI.Hosting.Tests.csproj`
- **Expected:** 241 passed. UI acceptance tests still fail.

### [x] Step 4: Create the view models of the dialog

- **Files:** in `Src/CelloManager.UI/ViewModels/Foil`: `FoilInput.cs`, `FoilOption.cs`, `CustomOrderPositionViewModel.cs`, `CustomOrderViewModel.cs` (create), `FoilEditorViewModel.cs` (modify)
- **Read first:** `DeliveryViewModel.cs`, `DeliveryPositionViewModel.cs`, `FoilEditorViewModel.cs`, `FoilsViewerViewModel.cs`, `Src/ColloManager.Services/ReadySpoolSorter.cs`
- **Change:**
  - `internal static class FoilInput`: move `GetNameError` and `GetCategoryError` from `FoilEditorViewModel` here as `public static`, unchanged. The editor uses them from here.
  - `public sealed record FoilOption(SpoolName Name, SpoolCategory Category)` with `string Label` = category, space, name (`Matt 50`). It must be a record: its value equality keeps the selection when the stock changes.
  - `CustomOrderPositionViewModel(FoilOption foil, int amount, bool isNew, ErrorDispatcher errorDispatcher)`: `EntityId SpoolId` from `SpoolData.CreateId`, `string Label`, reactive `int? Amount` and `bool IsNew`, `[ObservableAsProperty]` `string? AmountError` and `string Title`, computed `bool IsValid`, `OrderPosition ToPosition()` and `public static string? GetAmountError(int? amount)`. The static method returns null for null and 1 to `OrderPosition.MaxAmount`, otherwise `Der Wert muss zwischen 1 und 32766 liegen.` (limit from the constant). `AmountError` shows `Bitte die Menge eingeben.` for null. `Title` is `Matt 50`, or `Matt 50 (neu)` while `IsNew`.
  - `CustomOrderViewModel(ErrorDispatcher errorDispatcher, ISpoolManager spoolManager, IOrderManager orderManager, ISnackbarService snackbarService, bool openMail, Func<CustomOrderViewModel, Task> place)` with the members in the following table. It disposes its commands and, in an override of `Dispose(bool disposing)` after the base call, all positions.

  | Member | Behavior |
  | --- | --- |
  | `IReadOnlyList<FoilOption> Foils` | From `CurrentSpools` through `ObserveOnUserInterface()` and `ToCollection()`, sorted with `CategorySorter`, then `NameSorter`. The same subscription keeps the ids of the known foils and updates `IsNew` of every position |
  | `FoilOption? SelectedFoil`, `string? Name`, `string? Category`, `int? Amount`, `bool OpenMail` | Reactive input; `OpenMail` starts with the constructor argument |
  | `bool IsNewFoil`, `SwitchInputCommand` | Changes between known and new foil and clears `SelectedFoil`, `Name`, `Category` and `Message` |
  | `NameError`, `CategoryError`, `AmountError` | From `FoilInput` and `GetAmountError`; empty fields are not explained |
  | `ImmutableList<CustomOrderPositionViewModel> Positions` | Reactive, starts empty, new positions at the end |
  | `AddCommand` | Enabled if a foil is selected or name and category are valid, and the amount is not null and valid. A foil that is not listed is appended. For a listed one (same `SpoolId`) the amount is added. If the listed amount is invalid: `Message` = `Die Menge von „Matt 50“ in der Liste ist ungültig. Bitte zuerst korrigieren.` If the sum exceeds the maximum: `Message` = `Zusammen wären es mehr als 32766 Rollen. Es wurde nichts geändert.` In both cases list and input stay. After success the input is cleared, also the amount, and `Message` is null |
  | `ClearInputCommand` | Clears all input fields and `Message` |
  | `RemoveCommand` (parameter: the position) | Clears `Message`, removes the position from `Positions` first and then disposes it |
  | `AdoptMissingCommand` | Enabled by `CanOrder`, as in `FoilsViewerViewModel.CanPlaceOrder`. Sets `bool IsAdopting` during the request, resets it in `finally`. Appends the result of `GetMissingPositions`, sorted by category and name, but skips listed foils. An empty result shows the snackbar `Es gibt nichts zu bestellen.` (`Info`). Exceptions go to `ErrorDispatcher.Send` |
  | `bool IsListValid`, `string Total` | See the critical code. Valid if there is at least one position and all are valid. `Gesamt: 5 Rollen`, `Gesamt: 1 Rolle`; invalid amounts count as 0; sum up as `long` |
  | `bool HasPendingInput` | `SelectedFoil` or `Amount` is not null, or `Name` or `Category` is not empty |
  | `PlaceCommand` | Enabled if `IsListValid`, not `HasPendingInput` and not `IsAdopting`; calls `place(this)` |
  | `ImmutableList<OrderPosition> ToPositions()` | All positions in the order of the list |

- **Critical code:** the source of `IsListValid` and `Total`, for which `using System.Reactive;` and `using System.Reactive.Linq;` are needed. `.Switch()` as an extension is ambiguous here and does not compile.
  ```csharp
  IObservable<ImmutableList<CustomOrderPositionViewModel>> changed = Observable.Switch(
      this.WhenAnyValue(m => m.Positions)
          .Select(positions => positions.Select(position => position.WhenAnyValue(p => p.Amount).Select(_ => Unit.Default))
                                        .Merge()
                                        .StartWith(Unit.Default)
                                        .Select(_ => positions)));
  ```
- **Do not:** register these view models, use `[ObservableAsProperty]` values of a position to decide whether the list is valid (they may lag behind; use `IsValid`), or compare foils by label.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj`
- **Expected:** builds; still exactly the 36 UI acceptance tests fail and `FoilEditorTests` pass.

### [x] Step 5: Show the dialog on the orders page

- **Files:** `Src/CelloManager.UI/ViewModels/Foil/OrdersViewModel.cs`, `Src/CelloManager.UI/Pages/Orders.razor` (modify); in `Src/CelloManager.UI/Components/Foil`: `CustomOrderDialog.razor`, `CustomOrderForm.razor`, `CustomOrderPositionField.razor` (create)
- **Read first:** `.claude/skills/flare-blazor/SKILL.md`, `Components/Foil/DeliveryForm.razor`, `DeliveryPositionField.razor`, `FoilEditorPanel.razor`, `FoilsViewerViewModel.PlaceOrder`
- **Change in `OrdersViewModel`:**
  - The constructor additionally takes `ISpoolManager` and `IOrderMailManager`. A subscription to `Settings` keeps `OpenOnOrder` in a field, as in `FoilsViewerViewModel`.
  - Reactive `CustomOrderViewModel? CustomOrder` (private setter) and `bool IsCustomOrderDialogOpen`; `OpenCustomOrderCommand` and `CancelCustomOrderCommand` work like `CheckDelivery` and `CancelDelivery`, with a second `SerialDisposable`. Every opening creates a new `CustomOrderViewModel` with the current value of the option.
  - `private async Task PlaceCustomOrder(CustomOrderViewModel order)` is passed as `place`. It reads `order.OpenMail` before the request, calls `_orderManager.PlaceCustomOrder(order.ToPositions())`, shows `Die Bestellung wurde angelegt.` (`Success`), closes the dialog only if `ReferenceEquals(CustomOrder, order)`, and then calls `_orderMail.Open(placed.Id)` if the mail was wanted. Exceptions go to `ErrorDispatcher.Send`; the dialog then stays open.
- **Change in `Orders.razor`:** above the existing `@if`, so that it is visible with and without orders, a centered `FlareStack Row` with the button `Eigene Bestellung` (`ButtonVariant.Filled`, through `CommandHelper`) and a distance of `FlareSpacing.Large` below. The description of the empty state becomes `Neue Bestellungen werden auf der Seite „Folien“ mit „Bestellen“ oder hier mit „Eigene Bestellung“ angelegt.` Add `<CustomOrderDialog ViewModel="ViewModel"/>` after `<OrderMailDialog/>`.
- **`CustomOrderDialog`** inherits `ReactiveComponentBase<OrdersViewModel>`: `FlareDialog` with the title `Eigene Bestellung`, `CloseOnScrimClick="false"` and `@bind-Visible`. Content: `CustomOrderForm` with `@key="ViewModel.CustomOrder"`. Actions: `Abbrechen` (`Text`) and `Bestellen` (`Filled`, `PlaceCommand`); the `CommandHelper` of the latter also has `@key="ViewModel.CustomOrder"`, so that it does not keep the command of the previous dialog.
- **`CustomOrderForm`** inherits `ReactiveComponentBase<CustomOrderViewModel>` and shows in a `FlareStack`, from top to bottom:
  1. button `Bedarf übernehmen` (`Outlined`);
  2. either the select `Folie` or, if `IsNewFoil`, the text fields `Name` and `Kategorie` as in `FoilEditorPanel`;
  3. numeric field `Menge` (`TValue="int?"`, `Required`, `Immediate`);
  4. a row with the button `Neue Folie eingeben` or, if `IsNewFoil`, `Vorhandene Folie wählen` (`Text`) and the button `Hinzufügen` (`Tonal`);
  5. `Message` as `FlareAlert` with `AlertSeverity.Error`;
  6. per position, with `@key="position"`, a `FlareStack Row StretchFirst` with `CustomOrderPositionField` and a `FlareIconButton` (`FlareIcons.Delete`, `Tooltip="Entfernen"`, `AriaLabel` = `Label` + ` entfernen`); `FlareIcons` needs `@using Flare.Icons`;
  7. `Total`;
  8. if `HasPendingInput`, a `FlareAlert` with `AlertSeverity.Info` and the text `Die angefangene Eingabe ist noch nicht in der Liste. Bitte hinzufügen oder leeren.`, below it the button `Eingabe leeren` (`Text`);
  9. `FlareSwitch` `E-Mail danach öffnen`.
- **`CustomOrderPositionField`** follows `DeliveryPositionField`, with `Title` as label and without helper text.
- **Critical code:** the select, whose parameters are not used elsewhere in the repository:
  ```razor
  <FlareSelect TValue="FoilOption" Label="Folie" Placeholder="Folie wählen" Searchable NoResultsText="Keine Folie gefunden"
               Items="ViewModel.Foils" ItemLabel="@(foil => foil.Label)" GroupBy="@(foil => foil.Category.Value)"
               @bind-Value="ViewModel.SelectedFoil"/>
  ```
- **Do not:** add the placed order to `Orders` yourself, set `Clearable` (English name for screen readers), or use `Min` and `Max` on the numeric fields; the view model explains invalid values.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj`, then `dotnet build Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/CelloManager.UI.Hosting.csproj`
- **Expected:** 265 passed; build without errors and without `RZ10012`.

### [x] Step 6: Update the documentation

- **Files:** `docs/features/orders.md`, `docs/features/order-mail.md`, `CHANGELOG.md` (modify), all in German
- **Change in `orders.md`:**
  - "Ziel": add that own orders of freely chosen foils and amounts are possible as well.
  - "Verhalten": describe, after the point about the page "Bestellungen", that „Eigene Bestellung“ opens a dialog in which foils and amounts are put together, that „Bedarf übernehmen“ fills in what is missing, and that „Bestellen“ creates the order. The point about the empty page keeps its hint. Renumber the list.
  - "Eigene Bestellung": remove the paragraph `Mit der Umsetzung ändern sich außerdem ...`, because it is then done. In the sketch, nothing changes.
  - "Abgrenzung": remove `keine Auswahl der Mengen beim Bestellen`; add `keine anderen Artikel als Folien, keine Notiz oder Auftragsnummer, kein abweichendes Bestelldatum`.
- **Change in `order-mail.md`:** in "Verhalten", after the sentence `Auf Wunsch geschieht das schon direkt nach „Bestellen“.`, add that a switch in the dialog decides for a custom order.
- **Change in `CHANGELOG.md`:** under `## [Unveröffentlicht]`, before `### Verbessert`, a section `### Neu` with one entry: on the page „Bestellungen“, „Eigene Bestellung“ creates an order with freely chosen foils and amounts, also for foils that do not exist yet; „Bedarf übernehmen“ fills in the missing rolls.
- **Do not:** remove or change any mark `(approved)`, merge the two R4 entries or change the status. The reviewer does this.
- **Run:** `git diff --stat -- docs CHANGELOG.md`
- **Expected:** the three files and the user's `docs/ideas.md`, which is unchanged compared to the preflight.

### [x] Step 7: Verify everything

- **Run:** the four test commands, `git diff c1146904cf6d60fc1bdb318b2e946cb24afdc433 -- Src/ColloManager.Services.Tests Src/CelloManager.Core.Tests Src/CelloManager.UI.Tests Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` and `git grep -n NotImplementedException -- Src/CelloManager.Core/Logic/Foil/OrderManager.cs Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/OrderManagerApi.cs`
- **Expected:** 39, 306, 265 and 241 passed; the other two commands print nothing.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--DatabaseDirectory=C:\Temp\cello` and use an HTTP address other than `localhost`. Check once on the first visit (server) and once after a reload (WebAssembly).

1. "Eigene Bestellung" is centered above the cards and above the empty state, at about 360 px and in a wide window.
2. The list of foils opens inside the dialog, is not cut off, is grouped by category and filters while typing. Selecting works with arrow keys and Enter; Escape in the open list does not discard the dialog.
3. With 20 positions the dialog scrolls and "Bestellen" stays reachable. Labels are readable at 360 px.
4. A custom order with one known and one new foil appears as a card in a second browser; the need on the page "Folien" follows; the delivery creates the new foil.
5. Rename and delete a listed foil in the second browser: the mark "neu" appears without losing the input.
6. With the switch on, the mail program opens after ordering; the page and a dialog that is opened again are not disturbed.
7. An agent cannot check that a real mail program shows the text; name this in the report.

## Handover

Leave all changes uncommitted on `task/custom-orders`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because an endpoint is added, and additionally:

- removes the marks `(approved)` in `orders.md` (R4, R14 to R21, four error cases) and `order-mail.md` (R9) and joins the doubled R4 and R9 to one entry each;
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Add custom orders

Users can put together an order of chosen foils and amounts on the
orders page, also for foils that do not exist yet, and start from the
calculated need. The amounts count as ordered like those of any other
order.

The need is read under the lock of the repository, because a delivery
changes foils and orders one after the other. The manager checks the
positions as well as the endpoint, since the user interface calls it
directly while it runs on the server.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [x] R4, R14 to R21, mail R9 and the error cases: acceptance tests pass unchanged (steps 1 to 5)
- [x] Existing behavior: all other tests give their baseline result (step 7)
- [x] No stub left, no `RZ10012` (steps 5 and 7)
- [x] Specifications and changelog updated, marks left to the reviewer (step 6)
- [x] UI checks reported as open by the implementer and done by the reviewer, see "Review"

## Review

- The UI check found that `FlareSelect` keeps its search text after a choice, so that the search for the next foil found nothing. `CustomOrderViewModel.InputNumber` is the key of the select and changes whenever the input is cleared. The reviewer added the test `SearchTextIsDiscardedWithTheInput` (two cases) to `CustomOrderTests`, so the UI project now has 267 tests.
- UI checks 1 to 6 passed over `http://<host name>`, ordering on the server and in WebAssembly, the others in WebAssembly only. Not checked: the text in a real mail program.
