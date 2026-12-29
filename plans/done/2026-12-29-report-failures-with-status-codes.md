# Report failed imports and unknown orders with status codes

- **Status:** done
- **Implementer:** small local model (such as Qwen3.5-9B) or stronger.

## Goal

A failed import and the completion of an unknown order no longer look successful to HTTP clients. The Blazor client still receives the import error as a value and learns whether an order was completed.

## Decisions

1. **Failed imports return 422** with the unchanged `ErrorMessage` as JSON. The host already uses 400 with a text body for untrusted host names, so the client could not tell the two apart.
2. **Every import error returns 422**, including unexpected exceptions, because `ISpoolManager` reports both as `ErrorMessage`.
3. **Unknown or already completed orders return 404.** `IOrderManager.CompledOrder` returns `false` for them.
4. **A completion request without an order, its `id` or its `spools` returns 400**, because the endpoint reads them to decide between 200 and 404.

## Acceptance criteria

| Case | Result |
|---|---|
| `/import` or `/legacyImport` fails | 422 with `name` and `message` |
| Blank import body | 422 |
| Import succeeds | 200 |
| Client proxy, import fails / succeeds | Returns the `ErrorMessage` / `null`, does not throw |
| Order completed for the first / second time | 200 / 404 |
| Order without `id` or `spools`, or no order | 400 |
| `CompledOrder` in the backend and the client proxy | `true` if completed, `false` if unknown |

## Scope

- **Modify:**
  - `NewUI/ColloManager.Services/Logic/Foil/Orders/IOrderManager.cs`
  - `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs`
  - `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/OrderManagerApi.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/ISpoolManagerApi.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/SpoolManagerApi.cs`
  - `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/OrderManagerApi.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolManagerApi.cs`
  - `NewUI/CelloManager.UI.Hosting/README.md`
- **Unchanged:** `ISpoolManager`, `SpoolManager`, `IOrderManagerApi`, `ErrorMessage`, `/place-order` (its 200 with `false` means that nothing had to be ordered), `/export`.
- **Out of scope, report only:** `/export` also returns 200 if the export fails.

There are two classes named `OrderManagerApi` and two named `SpoolManagerApi`: the client proxies in `CelloManager.UI.Hosting.Client/Core` and the server endpoints in `CelloManager.UI.Hosting/Services`. Check the path in every step.

## Assumptions and blockers

- Confirmed: no Razor page calls the imports or `CompledOrder`.
- Confirmed: the client library throws `Observables.RestAPI.ApiException` for every status code that is not successful.
- No blockers. The solution and the intermediate results after steps 3 and 6 were tested in temporary worktrees.

## Rules for this task

- Run only the tests; they use disposable databases. Do not start the host with `dotnet run` and do not open a real database.
- The application runs over plain HTTP on an intranet. Do not add anything that needs HTTPS.
- Do not build `CelloManager.slnx`: `Test\ConsoleApp1` is known to be broken.
- Identifiers and comments in English, methods under 40 lines, file-scoped namespaces, four spaces, constructor injection.
- Small models do not commit. Nobody pushes. Never commit `plans/`.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch / base branch:** `task/report-failures-with-status-codes` / `UI_Rewrite`
- **Commit:** `2d025fbedb4e3fa1c5e2491837cb578fb59fbceb`
- **Protected files:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/FailureStatusCodeTests.cs`
- **Expected before the implementation:** Hosting 10 failed, 37 passed, 47 in total. Core 60/60 passed.

| Test | Covers |
|---|---|
| `FailedImport_ReturnsUnprocessableContentWithTheError` (2 cases) | Failed import |
| `BlankImport_ReturnsUnprocessableContent` (2 cases) | Blank body |
| `SuccessfulImport_ReturnsOk` (2 cases, regression guard) | Successful import |
| `ClientProxy_ReturnsTheImportErrorInsteadOfThrowing` (regression guard) | Client, failed import |
| `ClientProxy_ReturnsNullForASuccessfulImport` (regression guard) | Client, successful import |
| `CompletingAnOrder_SucceedsOnceAndThenReturnsNotFound` | 200, then 404 |
| `CompletionWithIncompleteOrder_ReturnsBadRequest` (4 cases) | Incomplete order |
| `OrderManagerAndClientProxy_ReportWhetherTheOrderWasCompleted` | Return value |

**Core test command:**

```powershell
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
```

**Hosting test command:**

```powershell
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

## Preflight

```powershell
git switch task/report-failures-with-status-codes
git branch --show-current
git status --short
```

Expected: `task/report-failures-with-status-codes` and exactly these three entries, which are user changes and stay untouched:

- `AD "CelloManager.sln - Kopie.DotSettings"`
- ` M NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (a null check at the start of `UpdateSpool`)
- `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`

If `git switch` refuses, stop and report. Then run both test commands and expect the results above.

## Steps

Steps 1 and 2 leave the code uncompilable until step 3 is done, and step 5 until step 6 is done. This is expected.

### [x] Step 1: Return the result in the contract

- **File:** `NewUI/ColloManager.Services/Logic/Foil/Orders/IOrderManager.cs` (modify)
- **Location:** at the anchor `Task CompledOrder(PendingOrder order, bool skipApplying);`
- **Change:** Change the return type to `Task<bool>`. Add a one-line XML summary: it completes an order and returns false if the order does not exist, for example because it was already completed.
- **Run:** `git diff --stat`
- **Expected:** the file is listed. Do not build yet.
- **If it fails:** follow the stop rules.

### [x] Step 2: Return the result in the backend

- **File:** `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs` (modify)
- **Location:** `CompledOrder`, at the anchor `public async Task CompledOrder(PendingOrder order, bool skipApplying)`
- **Change:** Return `Task<bool>`: `false` where the method returned early, `true` after the log call.
- **Run:** the Core test command
- **Expected:** all 60 tests pass (the Core tests do not use the client).
- **If it fails:** follow the stop rules.

### [x] Step 3: Return the result in the client proxy

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/OrderManagerApi.cs` (modify)
- **Location:** replace the whole member at the anchor `public Task CompledOrder(PendingOrder order, bool skipApplying)`
- **Change:** Add `using System.Net;` and `using Observables.RestAPI;`. The method becomes `public async Task<bool> CompledOrder(PendingOrder order, bool skipApplying)`. It awaits the same call to `orders.CompledOrder` with `ConfigureAwait(false)` and returns `true`. It returns `false` if the call throws an `ApiException` with status 404. Other exceptions are not caught.
- **Critical code:**
  ```csharp
  catch (ApiException e) when (e.StatusCode == HttpStatusCode.NotFound)
  ```
- **Run:** the Hosting test command
- **Expected:** compiles; still the same 10 failures, because the server does not return 404 yet.
- **If it fails:** follow the stop rules.

### [x] Step 4: Return 404 and 400 for orders

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/OrderManagerApi.cs` (modify)
- **Read first:** `Update` in `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolPriceManagerApi.cs`
- **Location:** replace the whole method `CompledOrder`, at the anchor `private static Task CompledOrder(`
- **Change:** Add `using Microsoft.AspNetCore.Http.HttpResults;`. The method becomes `async`, keeps its parameters and returns `Task<Results<Ok, NotFound, ProblemHttpResult>>`:
  - Incomplete order: `TypedResults.Problem` with the text `An order with id and spools is required.` and status 400.
  - `orderManager.CompledOrder(order, request.SkipApplying)` returns `true`: `TypedResults.Ok()`; `false`: `TypedResults.NotFound()`.
- **Critical code:**
  ```csharp
  // Properties missing in the JSON leave the id uninitialized, which would throw on first access.
  if (request.Order is not { Spools: not null } order || !order.Id.IsInitialized())
  ```
- **Run:** the Hosting test command
- **Expected:** 4 failures remain: both cases of `FailedImport_ReturnsUnprocessableContentWithTheError` and of `BlankImport_ReturnsUnprocessableContent`.
- **If it fails:** follow the stop rules.

### [x] Step 5: Stop reading a body after a successful import

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/ISpoolManagerApi.cs` (modify)
- **Location:** at the anchors `Task<ErrorMessage?> ImportFromJson([Body]string data);` and `Task<ErrorMessage?> ImportFromLegacy([Body]string data);`
- **Change:** Change both return types to `Task`. Keep the attributes and parameters.
- **Run:** `git diff --stat`
- **Expected:** the file is listed. Do not build yet.
- **If it fails:** follow the stop rules.

### [x] Step 6: Convert 422 to an error message in the client

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/SpoolManagerApi.cs` (modify)
- **Location:** at the anchors `=> spoolManagerApi.ImportFromJson(data);` and `=> spoolManagerApi.ImportFromLegacy(data);`
- **Change:** Add `using System.Net;` and `using Observables.RestAPI;`. Both methods keep their signature and pass the task of the API call to a new method `private static async Task<ErrorMessage?> RunImport(Task import)`. It awaits the task with `ConfigureAwait(false)` and returns `null`. For an `ApiException` with status 422 it returns the content of the response. Other exceptions are not caught.
- **Critical code:**
  ```csharp
  catch (ApiException e) when (e.StatusCode == HttpStatusCode.UnprocessableEntity)
  {
      return await e.GetContentAsAsync<ErrorMessage>().ConfigureAwait(false);
  }
  ```
- **Run:** the Hosting test command
- **Expected:** exactly 5 failures: the 4 of step 4 and `ClientProxy_ReturnsTheImportErrorInsteadOfThrowing`. The last one fails only until step 7.
- **If it fails:** follow the stop rules.

### [x] Step 7: Return 422 for failed imports

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolManagerApi.cs` (modify)
- **Location:** the methods `ImportFromJson` and `ImportFromLegacy`, at the anchors `private static async Task<ErrorMessage?> ImportFromJson(` and `private static async Task<ErrorMessage?> ImportFromLegacy(`
- **Change:**
  - Add `using Microsoft.AspNetCore.Http.HttpResults;`, unless the file already contains it.
  - Both methods return `Task<Results<Ok, UnprocessableEntity<ErrorMessage>>>`. Pass both the error for a blank body and the awaited result of the manager to the method below and return its result.
  - Add the method below directly after `ImportFromLegacy`.
- **Critical code:**
  ```csharp
  private static Results<Ok, UnprocessableEntity<ErrorMessage>> ToResult(ErrorMessage? error)
      => error is null ? TypedResults.Ok() : TypedResults.UnprocessableEntity(error);
  ```
- **Run:** the Hosting test command
- **Expected:** all 47 tests pass.
- **If it fails:** follow the stop rules.

### [x] Step 8: Document the status code

- **File:** `NewUI/CelloManager.UI.Hosting/README.md` (modify)
- **Location:** insert a new list item after the line that starts with the anchor `- A JSON import must be a non-empty list`
- **Change:** State in one English list item that a failed import returns status 422 with `name` and `message` as JSON and a successful import returns 200.
- **Run:** `git diff --stat`
- **Expected:** the README is listed with one added line.
- **If it fails:** follow the stop rules.

## Final check and handover

Run both test commands. Expected: Core 60/60, Hosting 47/47.

Small models leave the changes uncommitted, report the changed files and check results, and stop. The reviewer follows "Final review" in `AGENTS.md`, including:

```powershell
git diff 2d025fbedb4e3fa1c5e2491837cb578fb59fbceb -- NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/FailureStatusCodeTests.cs
```

This must print nothing.

There are no manual UI checks: no page uses the changed calls yet.

## Completion checklist

- [x] Failed and blank imports return 422: `FailedImport_ReturnsUnprocessableContentWithTheError`, `BlankImport_ReturnsUnprocessableContent`
- [x] Successful imports return 200: `SuccessfulImport_ReturnsOk`
- [x] The client proxy keeps its behavior: both `ClientProxy_` tests
- [x] Unknown orders return 404: `CompletingAnOrder_SucceedsOnceAndThenReturnsNotFound`
- [x] Incomplete orders return 400: `CompletionWithIncompleteOrder_ReturnsBadRequest`
- [x] The result is returned: `OrderManagerAndClientProxy_ReportWhetherTheOrderWasCompleted`
- [x] Existing Core and Hosting tests pass
