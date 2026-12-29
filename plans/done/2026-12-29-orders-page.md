# Orders page with delivery note check

- **Status:** implemented, verified and merged. The manual UI checks are open.
- **Recommended implementer:** Sonnet, because the changes span several layers along existing patterns and the one critical part, the transactional booking in step 1, is given as code that the planner compiled and tested.

## Goal

The user places an order with a button in the foil viewer, sees every open order as a card on the page `/Orders`, and completes an order by comparing it with the delivery note. The amounts that were actually delivered are booked.

## Acceptance criteria

| # | Criterion | Test |
|---|---|---|
| 1 | The navigation drawer links to the orders page as `Bestellungen` | `PlaceOrderTests.NavigationContainsTheOrdersPage` |
| 2 | The foil viewer has a button `Bestellen` that is enabled only while the server reports that an order is possible | `PlaceOrderTests.ButtonFollowsWhetherAnOrderIsPossible` |
| 3 | A click places one order and shows a snackbar for "created" or "nothing to order" | `PlaceOrderTests.PlacingAnOrderReportsTheResult` |
| 4 | A failed order is reported through `ErrorDispatcher` and can be repeated | `PlaceOrderTests.FailedOrderIsReportedAndCanBeRepeated` |
| 5 | The orders page shows one card per order, newest first, with date, total and the spools per category; without orders it shows a hint | `OrdersPageTests.ShowsHintWithoutOrders`, `ShowsOneCardPerOrderWithTheNewestFirst`, `CardListsTheSpoolsPerCategoryAndTheTotal`, `CardUsesTheSingularForOneSpool` |
| 6 | Changes made by other clients appear without a reload | `OrdersPageTests.ChangesFromOtherClientsAreShown` |
| 7 | `Abschließen` opens a dialog with one field per ordered spool, prefilled with the ordered amount; opening or cancelling books nothing and cancelling discards the input | `DialogStartsWithTheOrderedAmountsAndBooksNothingYet`, `CancelBooksNothingAndDiscardsTheInput` |
| 8 | A deviation is marked at the field and summarized before booking; correcting it removes the warning | `DeviationIsPointedOutAndTheDeliveredAmountIsBooked`, `CorrectingADeviationRemovesTheWarning` |
| 9 | Empty, negative and too large amounts cannot be booked | `InvalidAmountCannotBeBooked` |
| 10 | Booking sends the delivered amounts, closes the dialog and removes the card | `MatchingDeliveryIsBookedAndRemovesTheCard`, `DeviationIsPointedOutAndTheDeliveredAmountIsBooked` |
| 11 | An order completed elsewhere is reported in the dialog; a failed request keeps the input and can be repeated; a late answer does not close the dialog of another order | `OrderCompletedElsewhereIsReportedInTheDialog`, `FailedBookingKeepsTheInputAndCanBeRepeated`, `LateAnswerDoesNotCloseTheDialogOfAnotherOrder` |
| 12 | The server books the delivered amounts exactly once and atomically; a deleted foil is created again only if it was delivered | `DeliveryBookingTests` (Core), `DeliveryRequestTests.ClientProxy_BooksTheDeliveredAmountsOnce` |
| 13 | A delivery that is invalid or does not match the order is rejected with 400 and changes nothing | `DeliveryRequestTests.InvalidDelivery_ReturnsBadRequestAndKeepsTheOrder`, `DeliveryBookingTests.DeliveryThatDoesNotMatchTheStoredOrderChangesNothing` |
| 14 | A request without delivered amounts still books the ordered ones | `DeliveryRequestTests.RequestWithoutDeliveredAmounts_BooksTheOrderedOnes` (regression guard) |

## Scope

- **Modify in `NewUI/`:** `CelloManager.Core/Data/SpoolRepository.cs`, `CelloManager.Core/Logic/Foil/OrderManager.cs`, `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/OrderManagerApi.cs`, `CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/OrderManagerApi.cs`, `CelloManager.UI/Layout/MainLayout.razor`, `CelloManager.UI/ViewModels/FoilsViewerViewModel.cs`, `CelloManager.UI/Pages/FoilsViewer.razor`, `CelloManager.UI/CelloManagerUI.cs`, `CelloManager.UI/Pages/Orders.razor`, `CelloManager.UI/Pages/Orders.razor.cs`.
- **Create in `NewUI/CelloManager.UI/`:** `ViewModels/OrderCategoryModel.cs`, `ViewModels/OrderModel.cs`, `ViewModels/DeliveryPositionViewModel.cs`, `ViewModels/DeliveryViewModel.cs`, `ViewModels/OrdersViewModel.cs`, `Components/DeliveryPositionField.razor`, `Components/DeliveryForm.razor`, `Components/DeliveryBookButton.razor`.
- **Already done with the acceptance tests:** `DeliveredSpool`, the property `Delivered` of `CompledOrderRequest` and the parameter `delivered` of `IOrderManager.CompledOrder`.
- **Unchanged:** database schema and migrations, event stream, `IOrderManagerApi`, `SerializerContext`, the rules that decide what is ordered, `CommandHelper`.
- **Out of scope:** uploading or reading a delivery note, keeping a remaining amount open, storing deviations, delivered foils that were not ordered (the user adds them in the foil editor), choosing amounts when ordering, cancelling an order.

## Assumptions and blockers

- Decided by the user: the dialog is prefilled with the ordered amounts and the user corrects deviations. The delivered amounts are booked and the order is closed. Missing spools can be ordered again as soon as the stock falls below the existing order threshold.
- Assumption: one card per order, as stated in the request.
- Design decisions: the button places the order without a further question, because the server calculates it and prevents duplicates. It sits in the tab header, so it is not shown while there are no foils. The summary in the dialog and the changed button text are the warning; there is no second confirmation.
- Existing limit: if a booking raises a stock above 32766, the server fails with an error and books nothing. This does not change.
- No blockers.

## Rules for this task

- Do not start the host and do not open a real database (`%APPDATA%\Tauron\CelloManager`). The tests use disposable data.
- Do not build `CelloManager.slnx`: `Test\ConsoleApp1` is known to be broken.
- Identifiers and comments in English, visible UI texts in German exactly as given here. Functions under 40 lines, four-space indentation, file-scoped namespaces, constructor injection, one type per file.
- MVVM: sorting, formatting, comparison and validation belong in the view models, not in `.razor` files. Bind commands through `CommandHelper`.
- Flare ignores unknown parameters without an error. Use only the parameters named here or already used in the repository.
- The application runs over plain HTTP. Do not use browser features that need HTTPS.
- Sonnet does not commit, merge or move this plan. Nobody pushes.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/orders-page`; **base branch:** `UI_Rewrite`
- **Commit:** `752fee8b363421e2342c4b6bc4a8ac72d120dc76`. It also contains the user's empty scaffold `Pages/Orders.razor` and `Orders.razor.cs`, which the tests render.
- **Protected files:** `NewUI/CelloManager.Core.Tests/DeliveryBookingTests.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/DeliveryRequestTests.cs` and all files in `NewUI/CelloManager.UI.Tests/`
- **Before the implementation:** the 9 cases of `DeliveryBookingTests` and 9 of the 10 cases of `DeliveryRequestTests` fail because of the stubs. All 23 cases of `PlaceOrderTests` (5) and `OrdersPageTests` (18) fail because the link, button, cards and hint are missing. `RequestWithoutDeliveredAmounts_BooksTheOrderedOnes` already passes.

## Preflight

```powershell
git branch --show-current
git status --short
dotnet test --project .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test --project .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test --project .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test --project .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

Expected:

- Branch `task/orders-page`.
- Exactly these existing user changes, which stay untouched: `A  .claude/scenarios/cb5fa1aba083463c.json`, `AD "CelloManager.sln - Kopie.DotSettings"`, `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`. Never run `git add`, `git restore` or `git stash`.
- Services: 25 passed. Core: 69 passed, 9 failed. UI: 83 passed, 23 failed. Hosting: 85 passed, 9 failed.

Below, "Core tests", "UI tests" and "Hosting tests" mean the matching command above, and "UI build" means `dotnet build .\NewUI\CelloManager.UI\CelloManager.UI.csproj`.

## Steps

### [x] Step 1: Book delivered amounts in the repository

- **File:** `NewUI/CelloManager.Core/Data/SpoolRepository.cs` (modify)
- **Read first:** `CompleteOrder`, `ApplyCompletion`
- **Location and change:**
  1. Add `using System.Collections.Immutable;`.
  2. `CompleteOrder` gets the last parameter `ImmutableList<DeliveredSpool>? delivered = null` and passes it to `ApplyCompletion`.
  3. `ApplyCompletion` gets the parameter `ImmutableList<DeliveredSpool>? delivered` between `skipApplying` and `changedSpools`.
  4. Insert the first snippet before the anchor `string[] spoolIds = [`.
  5. Insert the second snippet before the anchor `private static string IdToString`.
- **Critical code:**
  ```csharp
  if(delivered is not null)
  {
      ReplaceWithDelivered(spoolAmounts, delivered);
  }
  ```
  ```csharp
  // Throwing inside the work item keeps the order, because nothing has been saved yet.
  private static void ReplaceWithDelivered(Dictionary<EntityId, (OrderedSpool Spool, SpoolAmount Amount)> spoolAmounts, ImmutableList<DeliveredSpool> delivered)
  {
      if(delivered.Count != spoolAmounts.Count || !spoolAmounts.Keys.ToHashSet().SetEquals(delivered.Select(spool => spool.SpoolId)))
      {
          throw new ArgumentException("The delivery must contain every ordered spool exactly once.", nameof(delivered));
      }

      foreach (DeliveredSpool spool in delivered)
      {
          if(spool.Amount > 0)
          {
              spoolAmounts[spool.SpoolId] = (spoolAmounts[spool.SpoolId].Spool, spool.Amount);
          }
          else
          {
              // Booking 0 would create a deleted spool again.
              spoolAmounts.Remove(spool.SpoolId);
          }
      }
  }
  ```
- **Do not:** read amounts from the parameter `order`. It comes from the client; only the stored order is reliable. Do not validate before `if(skipApplying)`: skipping ignores the delivery.
- **Run:** Core tests
- **Expected:** 69 passed, the same 9 failed.
- **If it fails:** follow the stop rules.

### [x] Step 2: Pass the delivery through the order manager

- **File:** `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs` (modify)
- **Location:** method `CompledOrder`
- **Change:** remove the block `if(delivered is not null)` that throws `NotImplementedException`, and pass `delivered` as the third argument of `_repository.CompleteOrder`.
- **Run:** Core tests
- **Expected:** 78 passed, 0 failed.
- **If it fails:** follow the stop rules.

### [x] Step 3: Send the delivery from the client

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/OrderManagerApi.cs` (modify)
- **Location:** method `CompledOrder`
- **Change:** remove the block that throws `NotImplementedException`, and pass `delivered` as the third argument of `new CompledOrderRequest(...)`.
- **Run:** Hosting tests
- **Expected:** 85 passed, the same 9 failed, because the endpoint still ignores the delivery.
- **If it fails:** follow the stop rules.

### [x] Step 4: Validate and apply the delivery in the endpoint

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/OrderManagerApi.cs` (modify)
- **Location:** method `CompledOrder`, at the anchor `bool completed =` (insert the check before it); new private method `MatchesOrder` after `CompledOrder`
- **Change:** add `using System.Collections.Immutable;`. If `request.Delivered` is not null and `MatchesOrder` returns false, return `TypedResults.Problem("The delivery must contain a valid amount for every ordered spool exactly once.", statusCode: 400)`. Pass `request.Delivered` as the third argument of `orderManager.CompledOrder`.
- **Critical code:**
  ```csharp
  private static bool MatchesOrder(PendingOrder order, ImmutableList<DeliveredSpool> delivered)
  {
      // Missing JSON properties leave the values uninitialized, and -1 (NotSet) passes the deserialization.
      if(delivered.Any(spool => spool is null || !spool.SpoolId.IsInitialized() || !spool.Amount.IsInitialized() || spool.Amount.Value < 0))
      {
          return false;
      }

      HashSet<EntityId> ordered = [.. order.Spools.SelectMany(list => list.Spools).Select(spool => spool.SpoolId)];
      return delivered.Count == ordered.Count && ordered.SetEquals(delivered.Select(spool => spool.SpoolId));
  }
  ```
- **Run:** Hosting tests
- **Expected:** 94 passed, 0 failed.
- **If it fails:** follow the stop rules.

### [x] Step 5: Link the orders page

- **File:** `NewUI/CelloManager.UI/Layout/MainLayout.razor` (modify)
- **Location:** at the anchor `<FlareNavLink Href="editor">Editor</FlareNavLink>` (insert after, inside the same group)
- **Change:** add `<FlareNavLink Href="Orders">Bestellungen</FlareNavLink>`.
- **Do not:** write `/Orders`; links must be relative to the base element.
- **Run:** UI tests
- **Expected:** 84 passed, 22 failed; `NavigationContainsTheOrdersPage` passes.
- **If it fails:** follow the stop rules.

### [x] Step 6: Add the order command to the foil viewer's view model

- **File:** `NewUI/CelloManager.UI/ViewModels/FoilsViewerViewModel.cs` (modify)
- **Read first:** the whole file; `FoilViewModel.Book` in the same folder
- **Change:**
  - Add the usings `ColloManager.Services.Logic.Foil.Orders` and `Flare.Abstractions`.
  - Extend the constructor with `IOrderManager orderManager, ISnackbarService snackbarService` and store both in readonly fields. Set the fields first, then add the generated command to `CompositeDisposable` with `_ = PlaceOrderCommand.DisposeWith(CompositeDisposable);`.
  - Add `private async Task PlaceOrder()` with `[ReactiveCommand(CanExecute = nameof(CanPlaceOrder))]`. It awaits `_orderManager.PlaceOrder()`. For `true` it shows `Die Bestellung wurde angelegt.` with `SnackbarSeverity.Success`, for `false` `Es gibt nichts zu bestellen.` with `SnackbarSeverity.Info`. Every exception goes to `ErrorDispatcher.Send` and does not leave the method.
- **Critical code:**
  ```csharp
  private IObservable<bool> CanPlaceOrder() => _orderManager.CanOrder.StartWith(false);
  ```
- **Do not:** access `PlaceOrderCommand` before `_orderManager` is set; the command is created on first access and reads the field.
- **Run:** UI build
- **Expected:** 0 errors. The UI tests keep their result from step 5.
- **If it fails:** follow the stop rules.

### [x] Step 7: Show the order button

- **File:** `NewUI/CelloManager.UI/Pages/FoilsViewer.razor` (modify)
- **Location:** element `FlareTabs`
- **Change:** put the existing `@foreach` into `<ChildContent>` and add `<HeaderEnd>` before it. `HeaderEnd` contains a `CommandHelper` for `@ViewModel.PlaceOrderCommand` with `Context="cParam"` and in it a `FlareButton` with `Variant="ButtonVariant.Filled"` and the text `Bestellen`, bound to `cParam.OnExecute` and `cParam.IsDisabled`.
- **Do not:** wrap the page in another `FlareStack`; `FoilsViewerTests` expects exactly one. Do not omit `<ChildContent>`: a component with a second named fragment needs it.
- **Run:** UI tests
- **Expected:** 88 passed, 18 failed; all `PlaceOrderTests` and `FoilsViewerTests` pass, all `OrdersPageTests` fail.
- **If it fails:** follow the stop rules.

### [x] Step 8: Create the category model

- **File:** `NewUI/CelloManager.UI/ViewModels/OrderCategoryModel.cs` (create)
- **Change:** `public sealed record OrderCategoryModel(string Name, IReadOnlyList<string> Positions);`
- **Follow the pattern in:** `NewUI/CelloManager.UI/ViewModels/FoilCategoryModel.cs`
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 9: Create the card model

- **File:** `NewUI/CelloManager.UI/ViewModels/OrderModel.cs` (create)
- **Read first:** `PendingOrder`, `OrderedSpoolList` and `OrderedSpool` in `NewUI/ColloManager.Services/Data/`, `ReadySpoolSorter` in `NewUI/ColloManager.Services/`
- **Change:** `public sealed record OrderModel(PendingOrder Order, string Title, string Total, IReadOnlyList<OrderCategoryModel> Categories)` with `public static OrderModel Create(PendingOrder order)`:
  - `Title`: `Bestellung vom ` followed by `order.Time.ToLocalTime()` in the format `"g"` with `CultureInfo.CurrentCulture`.
  - `Total`: the sum of all amounts as `1 Rolle` or `{n} Rollen`.
  - `Categories`: sorted by `ReadySpoolSorter.CategorySorter`; the spools in each sorted by `ReadySpoolSorter.NameSorter` and formatted as `{name}: {amount}`.
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 10: Create the view model of one delivered spool

- **File:** `NewUI/CelloManager.UI/ViewModels/DeliveryPositionViewModel.cs` (create)
- **Read first:** `FoilEditorViewModel` in the same folder (`_amountErrorHelper`, `GetAmountError`)
- **Change:** `public sealed partial class DeliveryPositionViewModel : ViewModelBase`, constructor `(OrderedSpool spool, int ordered, ErrorDispatcher errorDispatcher)`.
  - Get-only: `EntityId SpoolId`; `string Label` = `{category} {name}`; `int Ordered`.
  - `[Reactive] public partial int? Delivered { get; set; }`, set to `ordered` in the constructor before the helpers are created.
  - `[ObservableAsProperty] public partial string? AmountError { get; }`: for null `Bitte die gelieferte Menge eingeben.`; for 0 to 32766 null; otherwise `Der Wert muss zwischen 0 und 32766 liegen.` (use `short.MaxValue` as the exclusive limit).
  - `[ObservableAsProperty] public partial string Comparison { get; }` with the initial value `string.Empty`: `Bestellt: {Ordered}`, and with a different delivered amount additionally `, Abweichung: {difference}`, where the difference is delivered minus ordered in the format `+0;-0`.
  - `bool IsValid` is true when the current `Delivered` has no error. `bool IsDeviating` is true when it is valid and differs from `Ordered`.
- **Do not:** base `IsValid` or `IsDeviating` on `AmountError` or `Comparison`. Those are updated by separate subscriptions, so step 11 could read an old value. Calculate from `Delivered`.
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 11: Create the view model of the delivery

- **File:** `NewUI/CelloManager.UI/ViewModels/DeliveryViewModel.cs` (create)
- **Change:** `public sealed partial class DeliveryViewModel : ViewModelBase`, constructor `(PendingOrder order, ErrorDispatcher errorDispatcher, Func<DeliveryViewModel, Task> book)`. Store `book` in a readonly field.
  - `PendingOrder Order`, get-only.
  - `IReadOnlyList<DeliveryPositionViewModel> Positions`, get-only: one per `SpoolId` with the summed amount, sorted by `Label` with `StringComparer.CurrentCulture`, each added to `CompositeDisposable`.
  - `[ObservableAsProperty] public partial bool IsValid { get; }`: all positions are valid.
  - `[ObservableAsProperty] public partial string? DeviationHint { get; }`: null without deviations, otherwise `Abweichende Positionen: {count} von {all}. Gebucht werden die gelieferten Mengen.`
  - `[Reactive] public partial string? Message { get; set; }`
  - `public ImmutableList<DeliveredSpool> ToDelivered()`: one entry per position, including those with 0.
  - Reactive command from `private Task Book() => _book(this);` with the critical `CanBook`. Add the command to `CompositeDisposable` at the end of the constructor.
- **Critical code:**
  ```csharp
  // Unit is System.Reactive.Unit; StartWith also covers an order without positions.
  IObservable<Unit> changed = Positions.Select(position => position.WhenAnyValue(p => p.Delivered).Select(_ => Unit.Default)).Merge().StartWith(Unit.Default);
  // IsValid and DeviationHint are both created from "changed" with Select, ToProperty and DisposeWith.

  private IObservable<bool> CanBook() => this.WhenAnyValue(m => m.IsValid);
  ```
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 12: Create the view model of the page

- **File:** `NewUI/CelloManager.UI/ViewModels/OrdersViewModel.cs` (create)
- **Read first:** `FoilsViewerViewModel` in the same folder
- **Change:** `public sealed partial class OrdersViewModel : ViewModelBase`, constructor `(ErrorDispatcher errorDispatcher, IOrderManager orderManager, ISnackbarService snackbarService)`.
  - `[ObservableAsProperty] public partial IReadOnlyList<OrderModel> Orders { get; }` from `orderManager.Orders` with `Transform(OrderModel.Create)`, `ToCollection()`, sorted by `Order.Time` descending, initial value `[]`.
  - `[Reactive] public partial DeliveryViewModel? Delivery { get; private set; }`
  - `[Reactive] public partial bool IsDeliveryDialogOpen { get; set; }`
  - Reactive command `CheckDelivery(OrderModel order)`: creates a new `DeliveryViewModel` with `Book` as callback, assigns it to `Delivery`, then to the `SerialDisposable`, and opens the dialog.
  - Reactive command `CancelDelivery()`: closes the dialog.
  - `private async Task Book(DeliveryViewModel delivery)`: sets `delivery.Message` to null and awaits `_orderManager.CompledOrder(delivery.Order, false, delivery.ToDelivered())`. For `false` it sets `delivery.Message` to `Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.` and keeps the dialog open. For `true` it shows the snackbar `Die Lieferung wurde gebucht.` (`Success`) and closes the dialog with the critical check. Every exception goes to `ErrorDispatcher.Send`; dialog and input stay.
  - Add a `SerialDisposable` field for the current delivery and both commands to `CompositeDisposable`.
- **Critical code:**
  ```csharp
  // The answer may arrive after the dialog was opened for another order.
  if(ReferenceEquals(Delivery, delivery))
  {
      IsDeliveryDialogOpen = false;
  }
  ```
- **Do not:** close the dialog or clear `Delivery` when the order disappears from `Orders`. A reconnect of the event stream removes and adds all orders and would discard the input.
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 13: Register the view model

- **File:** `NewUI/CelloManager.UI/CelloManagerUI.cs` (modify)
- **Location:** at the anchor `collection.AddScoped<PriceEditorViewModel>();` (insert after)
- **Change:** add `collection.AddScoped<OrdersViewModel>();`.
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 14: Create the field of one spool

- **File:** `NewUI/CelloManager.UI/Components/DeliveryPositionField.razor` (create)
- **Follow the pattern in:** `NewUI/CelloManager.UI/Components/FoilCard.razor` (base class, null check), `FoilEditorPanel.razor` (field `Anzahl`)
- **Change:** inherits `ReactiveComponentBase<DeliveryPositionViewModel>` and renders a `FlareNumericField` with `TValue="int?"`, `Label` from `Label`, `Required`, `Immediate`, `SelectAllOnFocus`, `@bind-Value="ViewModel.Delivered"`, `HelperText` from `Comparison` and `ErrorText` from `AmountError`.
- **Do not:** set `Min` or `Max`; the view model validates and shows the message.
- **Run:** UI build
- **Expected:** 0 errors, no warning `RZ10012`.
- **If it fails:** follow the stop rules.

### [x] Step 15: Create the content of the dialog

- **File:** `NewUI/CelloManager.UI/Components/DeliveryForm.razor` (create)
- **Change:** inherits `ReactiveComponentBase<DeliveryViewModel>`. A `FlareStack` contains, in this order:
  1. a `FlareText` with `Bitte die Mengen mit dem Lieferschein vergleichen und Abweichungen korrigieren.`
  2. one `DeliveryPositionField` per position with `@key="position"`
  3. if `DeviationHint` is not null, a `FlareAlert` with `Severity="AlertSeverity.Warning"` and the hint
  4. if `Message` is not null, a `FlareAlert` with `Severity="AlertSeverity.Error"` and the message
- **Run:** UI build
- **Expected:** 0 errors, no warning `RZ10012`.
- **If it fails:** follow the stop rules.

### [x] Step 16: Create the booking button

- **File:** `NewUI/CelloManager.UI/Components/DeliveryBookButton.razor` (create)
- **Change:** inherits `ReactiveComponentBase<DeliveryViewModel>`. A `CommandHelper` for `BookCommand` contains a `FlareButton` with `Variant="ButtonVariant.Filled"`. Its text is `Lieferung buchen` when `DeviationHint` is null, otherwise `Mit Abweichungen buchen`.
- **Do not:** put this button directly into the page. The page only observes `OrdersViewModel` and would not notice a changed `DeviationHint`.
- **Run:** UI build
- **Expected:** 0 errors, no warning `RZ10012`.
- **If it fails:** follow the stop rules.

### [x] Step 17: Free the base class of the page

- **File:** `NewUI/CelloManager.UI/Pages/Orders.razor.cs` (modify)
- **Change:** remove `: ComponentBase` and the unused `using`. The class stays `public partial class Orders`.
- **Do not:** skip this step; a second base class next to `@inherits` does not compile.
- **Run:** UI build
- **Expected:** 0 errors.
- **If it fails:** follow the stop rules.

### [x] Step 18: Build the page

- **File:** `NewUI/CelloManager.UI/Pages/Orders.razor` (modify, replace the whole content)
- **Read first:** `FoilsViewer.razor`, `Components/FoilCard.razor` and the dialog in `Components/FoilEditorPanel.razor`
- **Change:** keep `@page "/Orders"`, inherit `ReactiveInjectableComponentBase<OrdersViewModel>`, set `<InAppPageTitle Title="Bestellungen"/>`.
  - With orders: a `FlareStack` with `Gap="FlareSpacing.Large" Justify="FlareJustifyContent.Center" Align="FlareAlignItems.Start" Wrap Row` and one `FlareCard` per order (`@key` is the order id, `Elevation="1"`, `Variant="CardVariant.Elevated"`). `FlareCardHeader` shows `Title` and, as `Subtitle`, `Total`. `FlareCardContent` shows per category the name as `FlareText` with `Typo="TypographyScale.TitleSmall"` and one `FlareText` per position. `FlareCardActions` contains the button `Abschließen` (`ButtonVariant.Tonal`, `AriaLabel` is `{Title} abschließen`) in a `CommandHelper` for `CheckDeliveryCommand` with `CommandParameter="order"`.
  - Without orders: `FlareEmptyState` with the title `Keine offenen Bestellungen` and the description `Neue Bestellungen werden auf der Seite „Folien“ mit „Bestellen“ angelegt.`
  - Outside this distinction, whenever `ViewModel` is not null: a `FlareDialog` with `Title="Lieferschein prüfen"`, `CloseOnScrimClick="false"` and `@bind-Visible="ViewModel.IsDeliveryDialogOpen"`. `ChildContent` shows `DeliveryForm`. `ActionsContent` shows the button `Abbrechen` (`ButtonVariant.Text`, `CancelDeliveryCommand`) and `DeliveryBookButton`. Both components appear only if `Delivery` is not null and get `@key="ViewModel.Delivery"` and `ViewModel="ViewModel.Delivery"`.
- **Do not:** put the dialog into the branch with orders. It must survive when the last order disappears.
- **Run:** UI tests
- **Expected:** 106 passed, 0 failed.
- **If it fails:** follow the stop rules.

## Verification and handoff

1. Run the four test commands of the preflight. Expected: Services 25, Core 78, UI 106, Hosting 94 passed, 0 failed.
2. `dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj` has 0 errors and no warning `RZ10012`.
3. This command prints nothing:
   ```powershell
   git diff 752fee8b363421e2342c4b6bc4a8ac72d120dc76 -- NewUI/CelloManager.Core.Tests/DeliveryBookingTests.cs NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/DeliveryRequestTests.cs NewUI/CelloManager.UI.Tests
   ```
4. No `NotImplementedException` remains in `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs` and the client's `OrderManagerApi.cs`.
5. Leave the changes uncommitted, report the changed files and the check results, and stop. The reviewer does the final review, moves this plan to `plans/done/`, commits it with the changes and merges `task/orders-page` into `UI_Rewrite`.

The planner tested a complete trial implementation in a temporary worktree: Services 25, Core 78, UI 106 and Hosting 94 passed; UI and Core repeatedly. The appearance in a browser was not checked.

### Manual UI checks for the user

- [ ] The drawer entry `Bestellungen` opens the page and is highlighted; the app bar shows `Bestellungen`.
- [ ] `Bestellen` is at the end of the tab bar in the foil viewer and stays usable at about 360 px width with many categories.
- [ ] After ordering, the snackbar appears, the button is disabled and the order is shown as a card.
- [ ] Several cards with a different number of spools look tidy on a wide and a narrow window.
- [ ] A dialog with many spools scrolls, and its buttons stay reachable.
- [ ] With the keyboard: Tab reaches all fields and buttons, a focused field selects its value, Escape closes the dialog, a click next to the dialog does not.
- [ ] After booking a deviation, the foil viewer shows the delivered amounts.

## Completion checklist

- [x] Criteria 1 to 4: `PlaceOrderTests`
- [x] Criteria 5 to 11: `OrdersPageTests`
- [x] Criterion 12: `DeliveryBookingTests`, `ClientProxy_BooksTheDeliveredAmountsOnce`
- [x] Criteria 13 and 14: `DeliveryRequestTests`, `DeliveryBookingTests`
- [x] Existing tests keep their result; protected files are unchanged
- [x] Manual UI checks are reported as open
