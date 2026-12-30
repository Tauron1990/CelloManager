# Fix the known deviations from the service specification

- **Status:** ready
- **Recommended implementer:** Sonnet, because the changes span several layers but the design is decided and the only risky part, the reconnect in step 2, is given as compiled code that was tested in a real browser.

## Goal

Browsers restore a lost event connection by themselves and show errors again. The API of the spool manager rejects incomplete requests, reports failed exports and uses consistent routes. The entries in "Known deviations" of `docs/service-specification.md` that this plan fixes disappear.

## Findings

- `EventApi.TryReconnect` never reaches the reconnect and blocks the calling thread while it retries.
- **Not in the specification so far:** `ErrorDispatcher.Errors` uses `ObserveOn(Scheduler.Default)`, which starts a dedicated thread. WebAssembly does not support that, so `Send` throws `PlatformNotSupportedException` in the browser and **no error is ever shown as a snackbar**. Without step 1, the reconnect of step 2 ends at its first error message as well, although all tests of step 2 would pass.
- All streams share one connection, and the server sends the current state only at its beginning. The streams therefore have to be subscribed again together. The server sends no event for an empty collection.
- Nothing except one test helper uses `IOrderManager.GetAll`. The orders already arrive through the `Orders` stream.

## Decisions

1. **Reconnect:** one session for all streams. Attempts follow after 1, 2, 4, 8, 16 and then every 30 seconds, without an upper limit. One message per interruption.
2. **Dead connections:** 30 seconds without any event count as an interruption, because the server sends an `EventTick` every 10 seconds. This covers a server or network that disappears without closing the connection.
3. **Stale data:** collections keep their items while disconnected. The first event of the new session clears them before it is applied.
4. **Invalid payloads** are reported and skipped. A reconnect would deliver the same payload again.
5. **Routes:** `/api/spool-manager` with `can-delete`, `validate-modify` and `legacy-import`. The old routes return 404; there are no aliases. Client and server are deployed together, but external scripts and browser tabs opened before the deployment are affected (see "Manual checks and deployment").
6. **`create` accepts a body without `id`**, because the manager derives the id. `needAmount` -1 (not set) stays valid. `validate` keeps answering 200 with `false` for missing values, since that is its purpose.
7. **`GetAll` is removed** instead of corrected.
8. **Misspelled names stay.** The specification requires that: they are part of JSON, event names and a database column. The entry moves from the deviations to the rules in "Domain types".

## Acceptance criteria

| # | Case | Result |
|---|---|---|
| 1 | Event connection ends with or without an error | All streams are subscribed again exactly once; new values arrive |
| 2 | Server unavailable for hours | Attempts continue with the delays above; one message |
| 3 | Items deleted during the interruption | Visible while disconnected, gone after the reconnect, also if the collection is now empty |
| 4 | No event for 30 seconds | New connection |
| 5 | Invalid payload | Reported; connection and later values unaffected |
| 6 | `ErrorDispatcher.Errors` | Delivered in order without a dedicated thread |
| 7 | `create`, `delete`, `decrement`, `increment` with missing properties | 400, manager not called |
| 8 | Failed export | 422 with `ErrorMessage`; the client proxy returns it |
| 9 | New routes / old routes and `GET /api/order-manager/` | Reach the manager / 404 |
| 10 | `LogicModule` | Namespace `CelloManager.Core.Logic` |

## Scope

`Client` stands for `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`, `Host` for `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `HostTests` for `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`.

- **Modify:** `NewUI/ColloManager.Services/ErrorDispatcher.cs`, `NewUI/ColloManager.Services/Logic/Foil/Orders/IOrderManager.cs`; in `Client/Core` the files `EventApi.cs`, `ISpoolManagerApi.cs`, `ClientCoreConfig.cs`, `SpoolManagerApi.cs`, `IOrderManagerApi.cs`, `OrderManagerApi.cs`; in `Host/Services` the files `SpoolManagerApi.cs`, `OrderManagerApi.cs`; `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs`, `NewUI/CelloManager.Core/BackEndExtensions.cs`; the existing tests named in steps 7, 8, 9 and 14; `NewUI/CelloManager.UI.Hosting/README.md`, `AGENTS.md`, `docs/service-specification.md`.
- **Move:** `NewUI/CelloManager.Core/Logic/Foil/LogicModule.cs` to `NewUI/CelloManager.Core/Logic/LogicModule.cs`.
- **Unchanged:** `ISpoolManager`, `SpoolManager` in Core, repositories, database, migrations, `EventsApiHelper`, JSON names, all view models. The `Polly.Core` package stays referenced, although `EventApi` no longer uses it.

There are two classes named `SpoolManagerApi` and two named `OrderManagerApi`: the client proxies in `Client/Core` and the endpoints in `Host/Services`. Check the path in every step.

## Assumptions and blockers

- Confirmed: no page calls the export, the imports or `GetAll`.
- Confirmed in headless Edge with a disposable database: with steps 1 and 2 the page shows one message after the host is killed and displays a foil created after the restart without being reloaded. With step 2 alone it does not.
- No blockers.

## Rules for this task

- Run only the tests; they use disposable databases. Do not start the host with `dotnet run` and do not open a real database.
- The application runs over plain HTTP on an intranet. Do not add anything that needs HTTPS.
- Do not build `CelloManager.slnx`: `Test\ConsoleApp1` is known to be broken.
- Identifiers and comments in English, methods under 40 lines, file-scoped namespaces, four spaces, constructor injection.
- Keep the line endings and the byte order mark of existing files.
- Sonnet does not commit, merge or move the plan. Nobody pushes.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch / base branch:** `task/fix-service-deviations` / `master`
- **Commit:** `2f7c3d96c290cc8851ddec8b1af2a9b6d859cc7f`
- **Protected files:** `NewUI/ColloManager.Services.Tests/ErrorDispatcherTests.cs`, `HostTests/EventReconnectTests.cs`, `HostTests/SpoolManagerContractTests.cs`
- **Expected before the implementation:** Services 1 of 26 failed, Core 78/78 and UI 107/107 passed, Hosting 58 of 157 failed.
- **Stubs:** `IEventApiConnection.EventTick` is final. The `scheduler` parameter of `EventApi` is still unused.

| Test | Covers |
|---|---|
| `Errors_AreDeliveredInOrderWithoutADedicatedThread` | 6 |
| `InterruptedConnection_IsOpenedAgainAndDeliversNewValues` (2 cases), `Reconnect_SubscribesEveryStreamExactlyOnce`, `RealSseConnection_OpensOneRequestPerSessionAndReadsTheStateAgain`, `Dispose_StopsReconnecting` | 1 |
| `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce` | 2 |
| `Collections_KeepTheirItemsWhileDisconnectedAndDropDeletedOnesAfterwards` | 3 |
| `SilentConnection_IsReplacedAfterThirtySeconds` | 4 |
| `InvalidPayload_IsReportedWithoutEndingTheConnection` | 5 |
| `IncompleteSpool_ReturnsBadRequestWithoutCallingTheManager` (27 cases), `IncompleteExistQuery_ReturnsBadRequest` (3 cases) | 7 |
| `FailedExport_ReturnsUnprocessableContentWithTheError`, `ClientProxy_ReturnsTheExportOrItsError` | 8 |
| `CompleteRequest_ReachesTheManager` (12 cases), `Query_ReachesTheManager` (3 cases), `ClientRegistration_ReachesEveryRoute` | 9 |
| `RemovedRoute_ReturnsNotFound` (6 cases; the 3 for old sub-routes below the new base path are regression guards) | 9 |

`ClientProxy_ReturnsTheExportOrItsError` and `ClientRegistration_ReachesEveryRoute` already pass. They are regression guards that fail only between steps 3 and 6.

**Test commands** (from the repository root in PowerShell):

```powershell
# Services
dotnet test .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
# Core
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
# Hosting
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
# UI
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
```

## Preflight

```powershell
git switch task/fix-service-deviations
git branch --show-current
git status --short
```

Expected: `task/fix-service-deviations` and exactly these two entries, which are user changes and stay untouched:

- `AD "CelloManager.sln - Kopie.DotSettings"`
- `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`

Then run the four test commands and expect the results stated above.

## Steps

Steps 7, 11, 15 and 16 change several files, because each is one mechanical change or does not compile in between. Between steps 3 and 7, existing tests with the old routes fail as stated.

### [ ] Step 1: Deliver errors without a dedicated thread

- **File:** `NewUI/ColloManager.Services/ErrorDispatcher.cs` (modify)
- **Location:** `Errors`, at the anchor `_errors.ObserveOn(Scheduler.Default)`, and before the anchor `[Dispose] private readonly Subject<ErrorMessage> _errors`
- **Change:** Add the field below as the first member and pass it to `ObserveOn`.
- **Critical code:**
  ```csharp
  // ObserveOn would otherwise start a dedicated thread, which the browser does not support.
  private static readonly IScheduler DeliveryScheduler = Scheduler.Default.DisableOptimizations(typeof(ISchedulerLongRunning));
  ```
- **Do not:** use `TaskPoolScheduler` or remove `ObserveOn`. The first starts a thread as well, the second would run subscribers inside `Send`.
- **Run:** the Services test command
- **Expected:** 26/26 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 2: Restore the event connection

- **File:** `Client/Core/EventApi.cs` (modify)
- **Read first:** the whole file and `Client/Core/IEventApiConnection.cs`
- **Location:** replace the constructor body, the members `SpoolAmount`, `CompledPrice` and `CanOrder`, and everything from the anchor `private static IObservable<TType> Parse<TType>(` to the end of the class, including the nested classes
- **Change:**
  - Remove the `using` directives for `System.Diagnostics.CodeAnalysis`, `System.Runtime.ExceptionServices`, `Polly` and `Polly.Retry`. Add `System.Reactive` and `System.Reactive.Subjects`.
  - Add the fields `_canOrder`, `_compledPrice` and `_spoolAmount` as `ReplaySubject<bool>`, `ReplaySubject<SpoolPrice>` and `ReplaySubject<SpoolAmount>`, each with a buffer of 1. The three properties return them through `AsObservable()`.
  - Add the fields `JsonSerializerOptions _json`, `IScheduler _scheduler` and `int _failedAttempts`. The constructor assigns `_json` from the options and `_scheduler` from `scheduler ?? Scheduler.Default`.
  - Add `ClearCollections()`, which calls `Clear()` on the three intermediate caches.
  - Keep the three collection properties, the caches, `_dispatcher` and `_subscriptions` unchanged.
- **Critical code:** the constants, the end of the constructor and the methods:
  ```csharp
  private const int MaxDelaySeconds = 30;

  // The server sends an EventTick every ten seconds, so a longer silence means that the connection is dead.
  private static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(30);
  ```
  ```csharp
  IObservable<Action>[] streams =
  [
      ReadValue(connection.SpoolAmount, _spoolAmount),
      ReadValue(connection.CompledPrice, _compledPrice),
      ReadValue(connection.CanOrder, _canOrder),
      ReadChanges(connection.CurrentSpools, _readySpools),
      ReadChanges(connection.KnownCategorys, _knowenCategorys),
      ReadChanges(connection.PendingOrders, _pendingOrders),
      connection.EventTick.Select(_ => (Action)(() => { })),
  ];

  Observable.Defer(() => OpenSession(streams))
            .RetryWhen(errors => errors.SelectMany(_ => WaitForNextAttempt()))
            .Subscribe()
            .DisposeWith(_subscriptions);
  ```
  ```csharp
  /// <summary>
  ///     Subscribes all streams together, because they share one connection and the server sends the current state only at its
  ///     beginning. The first interrupted stream ends the session and with it the subscriptions of all others.
  /// </summary>
  private IObservable<Unit> OpenSession(IEnumerable<IObservable<Action>> streams)
  {
      var isRestored = false;

      return streams.Select(stream => stream.Concat(Observable.Throw<Action>(new InvalidOperationException("The event stream ended."))))
                    .Merge()
                    .Timeout(SilenceLimit, _scheduler)
                    .Do(apply =>
                        {
                            if(!isRestored)
                            {
                                isRestored = true;
                                _failedAttempts = 0;
                                ClearCollections();
                            }

                            apply();
                        })
                    .Select(_ => Unit.Default);
  }

  private IObservable<long> WaitForNextAttempt()
  {
      if(_failedAttempts == 0)
      {
          _dispatcher.Send(new ErrorMessage("Verbindung", "Die Verbindung zum Server ist unterbrochen und wird automatisch wiederhergestellt."));
      }

      double seconds = Math.Min(Math.Pow(2, _failedAttempts), MaxDelaySeconds);
      _failedAttempts++;
      return Observable.Timer(TimeSpan.FromSeconds(seconds), _scheduler);
  }

  private IObservable<Action> ReadValue<TType>(IObservable<string> source, IObserver<TType> target)
      => source.Select(data => Read<TType>(data, target.OnNext));

  private IObservable<Action> ReadChanges<TData, TId>(IObservable<string> source, IntermediateCache<TData, TId> cache)
      where TId : notnull
      where TData : notnull
      => source.Select(data => Read<Change<TData, TId>[]>(data, changes => cache.Edit(e => e.Clone(new ChangeSet<TData, TId>(changes)))));

  // A new connection would deliver the same invalid payload again, so it is reported and skipped.
  private Action Read<TType>(string data, Action<TType> apply)
      => () =>
         {
             try
             {
                 var typeInfo = (JsonTypeInfo<TType>)_json.GetTypeInfo(typeof(TType));
                 apply(JsonSerializer.Deserialize(data, typeInfo) ?? throw new JsonException("The SSE payload was deserialized to null."));
             }
             catch (Exception error)
             {
                 _dispatcher.Send(error);
             }
         };
  ```
- **Do not:** wait with Polly or anything else that blocks the thread, reconnect streams one by one, or enable `AutoReconnect` of the SSE library: it cannot clear stale items.
- **Run:** the Hosting test command
- **Expected:** all 9 tests in `EventReconnectTests` pass; 49 failures remain, all in `SpoolManagerContractTests`.
- **If it fails:** follow the stop rules.

### [ ] Step 3: Correct the endpoints of the spool manager

- **File:** `Host/Services/SpoolManagerApi.cs` (modify)
- **Read first:** `UpdateSpool`, `IsComplete` and `ToResult` in the same file
- **Change:**
  - **Routes:** `"/api/spoolmanager"` becomes `"/api/spool-manager"`, `"/canDelete/{spool}"` becomes `"/can-delete/{spool}"`, `"/validateModify"` becomes `"/validate-modify"`, `"/legacyImport"` becomes `"/legacy-import"`.
  - **Checks:** remove all calls of `ArgumentNullException.ThrowIfNull`. `ValidateName` and `Exist` need no replacement: ASP.NET Core answers a missing body or query value with 400.
  - Split `IsComplete`: a new method `HasContent` with the same parameter checks everything except the id; `IsComplete` returns `HasContent(spool) && spool.Id.IsInitialized()`. Mark the parameter of both with `[NotNullWhen(true)]` (`using System.Diagnostics.CodeAnalysis;`). Keep the existing comment above `IsComplete`.
  - `CreateSpool` returns `Task<Results<Ok<bool>, ProblemHttpResult>>`. Without `HasContent(data)`: `TypedResults.Problem` with the text `Name, category, amount and needAmount are required.` and status 400. Add a comment that the id is optional because the manager derives it.
  - `Delete` returns `Task<Results<Ok<bool>, ProblemHttpResult>>`, `RunDecrement` and `RunIncrement` return `Task<Results<Ok, ProblemHttpResult>>`. Without `IsComplete(model)` all three return the result of a new method `private static ProblemHttpResult IncompleteSpool()` with the text `A complete spool is required.` and status 400.
  - `ExportToJson` returns `Task<Results<Ok<ExportResult>, UnprocessableEntity<ErrorMessage>>>`.
- **Critical code:** the result of the export; `ExportResult` is a union type:
  ```csharp
  return result is ErrorMessage error ? TypedResults.UnprocessableEntity(error) : TypedResults.Ok(result);
  ```
- **Run:** the Hosting test command
- **Expected:** compiles; 37 failures. In `SpoolManagerContractTests` only `ClientProxy_ReturnsTheExportOrItsError`, `ClientRegistration_ReachesEveryRoute` and the case `/api/order-manager/` of `RemovedRoute_ReturnsNotFound` fail. The other failures are existing tests that still use the old routes until step 7.
- **If it fails:** follow the stop rules.

### [ ] Step 4: Use the new sub-routes in the client

- **File:** `Client/Core/ISpoolManagerApi.cs` (modify)
- **Location:** at the anchors `[Post("/validateModify")]`, `[Get("/canDelete/{spool}")]` and `[Post("/legacyImport")]`
- **Change:** The routes become `/validate-modify`, `/can-delete/{spool}` and `/legacy-import`.
- **Run:** `dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\CelloManager.UI.Hosting.Client.csproj`
- **Expected:** exit code 0.
- **If it fails:** follow the stop rules.

### [ ] Step 5: Use the new base path in the client

- **File:** `Client/Core/ClientCoreConfig.cs` (modify)
- **Location:** at the anchor `"api/spoolmanager"`
- **Change:** The path becomes `"api/spool-manager"`.
- **Do not:** add a leading slash. The path would ignore `PathBase`.
- **Run:** the build command of step 4: `dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\CelloManager.UI.Hosting.Client.csproj`
- **Expected:** exit code 0.
- **If it fails:** follow the stop rules.

### [ ] Step 6: Return a failed export as a value

- **File:** `Client/Core/SpoolManagerApi.cs` (modify)
- **Location:** replace the whole member at the anchor `public Task<ExportResult> ExportToJson()`
- **Change:** The method becomes `async` and awaits the same call with `ConfigureAwait(false)`. For an `ApiException` with status 422 it returns the `ErrorMessage` from the response, or `new ErrorMessage("Export", e.Message)` if the content is `null`. Other exceptions are not caught.
- **Follow the pattern in:** `RunImport` in the same file
- **Run:** the Hosting test command
- **Expected:** 35 failures: the case `/api/order-manager/` of `RemovedRoute_ReturnsNotFound` and the existing tests with old routes.
- **If it fails:** follow the stop rules.

### [ ] Step 7: Use the new routes in the existing tests

- **Files:** in `HostTests`: `ApiRoutingTests.cs`, `CrossSiteProtectionTests.cs`, `FailureStatusCodeTests.cs`, `SpaFallbackMethodTests.cs`, `SpoolRequestResultTests.cs`, `SpoolRequestValidationTests.cs` (modify)
- **Change:** Replace every `/api/spoolmanager` with `/api/spool-manager`, every `legacyImport` with `legacy-import` and every `"validateModify"` (with quotation marks) with `"validate-modify"`. Change nothing else.
- **Do not:** touch `SpoolManagerContractTests.cs`; it checks the old routes on purpose.
- **Run:** the Hosting test command
- **Expected:** exactly 1 failure: the case `/api/order-manager/` of `RemovedRoute_ReturnsNotFound`.
- **If it fails:** follow the stop rules.

### [ ] Step 8: Remove the order query from the order tests

- **File:** `NewUI/CelloManager.Core.Tests/OrderCompletionTests.cs` (modify)
- **Change:**
  - In `InitWithSpool`, remove everything from the comment `// The manager has its own asynchronous copy of the spools.` to the end of the `while` loop, and the parameter `OrderManager orderManager`. Adapt its 4 callers. `PlaceOrder` reads the repository directly, so the wait is not needed.
  - Change the 5 declarations `using OrderManager orderManager` to `OrderManager orderManager`, because step 11 removes `IDisposable`.
- **Run:** the Core test command
- **Expected:** 78/78 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 9: Prepare the delivery tests

- **File:** `NewUI/CelloManager.Core.Tests/DeliveryBookingTests.cs` (modify)
- **Location:** at the anchor `using OrderManager manager = new(`
- **Change:** Remove the keyword `using` from the declaration.
- **Run:** the Core test command
- **Expected:** 78/78 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 10: Remove the endpoint

- **File:** `Host/Services/OrderManagerApi.cs` (modify)
- **Change:** Remove the line `b.MapGet("/", GetAll);` and the method `GetAll`.
- **Run:** the Hosting test command
- **Expected:** 157/157 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 11: Remove the query from the backend

- **Files:** `NewUI/ColloManager.Services/Logic/Foil/Orders/IOrderManager.cs`, then `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs` (modify)
- **Change:**
  - Interface: remove `Task<PendingOrder> GetAll();`.
  - `OrderManager`: remove `GetAll`, the field `_spools` with its assignment, the field `_disposer`, the attribute `[Disposable]`, the keyword `partial`, the interface `IDisposable` and the unused directives `System.Reactive.Disposables` and `ReflectionIT.DisposeGenerator.Attributes`. Only `GetAll` used `_spools`, and only `_spools` used `_disposer`.
- **Run:** the Core test command
- **Expected:** 78/78 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 12: Remove the query from the client proxy

- **File:** `Client/Core/OrderManagerApi.cs` (modify)
- **Location:** at the anchor `public Task<PendingOrder> GetAll() => orders.GetAll();`
- **Change:** Remove the member.
- **Run:** `dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client\CelloManager.UI.Hosting.Client.csproj`
- **Expected:** exit code 0.
- **If it fails:** follow the stop rules.

### [ ] Step 13: Remove the query from the REST interface

- **File:** `Client/Core/IOrderManagerApi.cs` (modify)
- **Location:** at the anchor `Task<PendingOrder> GetAll();`
- **Change:** Remove the member and its attribute `[Get("/")]`.
- **Run:** the Hosting test command
- **Expected:** 157/157 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 14: Remove the query from the fake

- **File:** `NewUI/CelloManager.UI.Tests/FakeOrderManager.cs` (modify)
- **Location:** at the anchor `public Task<PendingOrder> GetAll() => throw new NotSupportedException();`
- **Change:** Remove the member.
- **Run:** the UI test command
- **Expected:** 107/107 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 15: Move `LogicModule`

- **Files:** `NewUI/CelloManager.Core/Logic/LogicModule.cs` (moved), `NewUI/CelloManager.Core/BackEndExtensions.cs` (modify)
- **Change:**
  - `git mv NewUI/CelloManager.Core/Logic/Foil/LogicModule.cs NewUI/CelloManager.Core/Logic/LogicModule.cs`
  - In the moved file, the namespace becomes `CelloManager.Core.Logic`. Add `using CelloManager.Core.Logic.Foil;`.
  - In `BackEndExtensions.cs`, `using CelloManager.Core.Logic.Foil;` becomes `using CelloManager.Core.Logic;`.
- **Run:** the Core test command
- **Expected:** 78/78 passed.
- **If it fails:** follow the stop rules.

### [ ] Step 16: Update the documentation

- **Files:** `NewUI/CelloManager.UI.Hosting/README.md`, `AGENTS.md`, `docs/service-specification.md` (modify)
- **Change:**
  - `README.md`: `/api/spoolmanager/import` becomes `/api/spool-manager/import`, `/api/spoolmanager/legacyImport` becomes `/api/spool-manager/legacy-import`. After the list item that starts with `- A failed import returns status 422`, add an item: `/api/spool-manager/export` answers a failed export in the same way.
  - `AGENTS.md`: `/api/spoolmanager` becomes `/api/spool-manager`.
  - `docs/service-specification.md`:
    - Remove the section "Known deviations" and the list item in the introduction that links to it.
    - Section 1, new list item: Misspelled names such as `Compled`, `Knowen` and `Lenght` are part of contracts and JSON. Keep them where they exist, but do not use them in new names.
    - Section 9, the row for `EventApi` in the table: a new stream is added to `streams` in the constructor, with `ReadChanges` and an `IntermediateCache` for collections, or `ReadValue` and a `ReplaySubject` for single values. A new cache must also be cleared in `ClearCollections`.
    - Section 9, after the sentence about the singleton: `EventApi` restores a lost connection for all streams together, with growing delays up to 30 seconds. 30 seconds without an event also count as lost. The first event of the new connection clears the collections, because the server sends nothing for empty ones.
    - Section "Errors", after the table: Code that runs in the browser must not start threads. `ObserveOn(Scheduler.Default)` does that and throws there, although all tests pass; `ErrorDispatcher` shows the alternative.
- **Run:** `git grep -nE "spoolmanager|legacyImport|validateModify|canDelete|known-deviations|ConnectComplex|ConnectSimple" -- NewUI docs AGENTS.md`
- **Expected:** only matches in `HostTests/SpoolManagerContractTests.cs`.
- **If it fails:** follow the stop rules.

## Final check and handover

Run all four test commands. Expected: Services 26/26, Core 78/78, Hosting 157/157, UI 107/107.

Leave the changes uncommitted, report the changed files, the check results and the open manual checks, and stop. The reviewer follows "Final review" in `AGENTS.md`, including:

```powershell
git diff 2f7c3d96c290cc8851ddec8b1af2a9b6d859cc7f -- NewUI/ColloManager.Services.Tests/ErrorDispatcherTests.cs NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/EventReconnectTests.cs NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/SpoolManagerContractTests.cs
```

This must print nothing.

## Manual checks and deployment

The user performs these checks with a disposable `DatabaseDirectory`, preferably from another machine over HTTP:

- [ ] Open the foils page and stop the host: the foils stay visible and one message about the interrupted connection appears.
- [ ] Start the host again: within about 30 seconds the page is up to date without a reload, and the selected category tab is still selected.
- [ ] Repeat this with an open delivery dialog: the entered amounts are kept.
- [ ] Stop the host and change the stock of a foil: an error message appears as a snackbar.

Before the deployment, change external scripts to the new routes. Browser tabs that were opened before the deployment have to be reloaded once.

## Completion checklist

- [ ] 1 to 5: `EventReconnectTests`
- [ ] 6: `ErrorDispatcherTests`
- [ ] 7 to 9: `SpoolManagerContractTests`
- [ ] 10: step 15, Core tests
- [ ] Existing tests pass; documentation updated
