# Reject incomplete spool requests

- **Status:** done
- **Implementer:** small local model (such as Qwen3.5-9B) or stronger.

## Goal

`/api/spoolmanager/update` and `/api/spoolmanager/validateModify` answer incomplete requests with 400 instead of crashing with 500. The log reports a removed spool only if one was removed.

## Cause

- JSON properties that are missing leave `OldData` and `Old` at `null` and value objects such as `SpoolAmount` uninitialized. The first access throws.
- `SpoolManager.Delete` logs "Spool removed" without checking the result.
- `RunIncrement` uses `[Body]` from the client library `Observables.RestAPI`. It only works because ASP.NET Core infers the request body anyway.

## Acceptance criteria

| Case | Result |
|---|---|
| `/update` without a complete `oldData`, without `amount` or without `needAmount` | 400, manager not called |
| `/validateModify` without a complete `old` | 400, manager not called |
| Complete request; `name` and `category` stay optional | 200 with the result of the manager |
| Deleting a missing spool | `false`, no "Spool removed" entry |
| Deleting an existing spool | `true`, exactly one "Spool removed" entry |
| `/increment` | Reads the spool from the body, as before |

A complete spool has `id`, `name`, `category`, `amount` and `needAmount`.

## Scope

- **Modify:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolManagerApi.cs`, `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (only `Delete`)
- **Unchanged:** contracts, client proxy, `UpdateSpool` and `ValidateModifyName` in `SpoolManager`.
- **Out of scope, report only:** `/create`, `/delete`, `/increment` and `/decrement` can still fail with 500 for incomplete spools.

## Assumptions and blockers

- Confirmed: the client always sends complete data.
- Confirmed: the user's uncommitted null check in `UpdateSpool` does not replace this change. With it alone, `/update` answers 200 with `false`.
- No blockers. The solution was compiled and passed all tests in a temporary worktree.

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

- **Task branch / base branch:** `task/reject-incomplete-spool-requests` / `UI_Rewrite`
- **Commit:** `4101f01c57625ed11d186d373029c7ce54b6f4fc`
- **Protected files:** `NewUI/CelloManager.Core.Tests/SpoolDeletionLogTests.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/SpoolRequestValidationTests.cs`
- **Expected before the implementation:** Hosting 15 failed, 40 passed, 55 in total (200 instead of 400). Core 1 failed, 60 passed, 61 in total.

| Test | Covers |
|---|---|
| `IncompleteUpdate_ReturnsBadRequest` (11 cases, 10 fail) | Incomplete `/update` |
| `IncompleteValidateModify_ReturnsBadRequest` (6 cases, 5 fail) | Incomplete `/validateModify` |
| `CompleteRequest_ReturnsTheResultOfTheManager` (4 cases, regression guard) | Complete requests |
| `Increment_ReadsTheSpoolFromTheBody` (regression guard) | `/increment` |
| `OnlyAnActualDeletionIsLogged` | Log entry |

The body `null` is already rejected and is a regression guard in both theories.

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
git switch task/reject-incomplete-spool-requests
git branch --show-current
git status --short
```

Expected: `task/reject-incomplete-spool-requests` and exactly these three entries, which are user changes and stay untouched:

- `AD "CelloManager.sln - Kopie.DotSettings"`
- ` M NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (a null check at the start of `UpdateSpool`)
- `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`

If `git switch` refuses, stop and report. Then run both test commands and expect the results above.

## Steps

### [x] Step 1: Validate update and validateModify

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolManagerApi.cs` (modify)
- **Read first:** `Update` in `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolPriceManagerApi.cs`
- **Location:** replace the whole methods `ValidateModifyName` and `UpdateSpool`, at the anchors `private static async Task<bool> ValidateModifyName(` and `private static async Task<bool> UpdateSpool(`
- **Change:**
  - Add `using Microsoft.AspNetCore.Http.HttpResults;`.
  - Both methods keep their parameters and return `Task<Results<Ok<bool>, ProblemHttpResult>>`. Remove their `ArgumentNullException.ThrowIfNull` calls.
  - `ValidateModifyName`: if `request.Old` is not complete, return a problem with the text `A complete old spool is required.` and status 400.
  - `UpdateSpool`: if `request.OldData` is not complete, or `request.Amount` or `request.NeedAmount` is not initialized, return a problem with the text `A complete old spool, amount and needAmount are required.` and status 400.
  - Otherwise call the manager with the same arguments as before and return its result in `TypedResults.Ok(...)`.
  - Add the method `IsComplete` below directly after `UpdateSpool`.
- **Follow the pattern in:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolPriceManagerApi.cs`, `Update`
- **Critical code:**
  ```csharp
  // Properties missing in the JSON leave the value objects uninitialized, which would throw on first access.
  private static bool IsComplete(SpoolData? spool)
      => spool is { Name: not null, Category: not null }
      && spool.Id.IsInitialized()
      && spool.Amount.IsInitialized()
      && spool.NeedAmount.IsInitialized();
  ```
- **Do not:** compare the amounts with a number to detect a missing value; that comparison throws. Do not reject a missing `request.Name` or `request.Category`; they are optional.
- **Run:** the Hosting test command
- **Expected:** all 55 tests pass.
- **If it fails:** follow the stop rules.

### [x] Step 2: Use the server attribute for the increment

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/SpoolManagerApi.cs` (modify)
- **Location:** `RunIncrement`, at the anchor `[Body] SpoolData model`
- **Change:** Replace `[Body]` with `[FromBody]` and delete the line `using Observables.RestAPI;`.
- **Run:** the Hosting test command
- **Expected:** all 55 tests pass.
- **If it fails:** follow the stop rules.

### [x] Step 3: Log only actual deletions

- **File:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (modify)
- **Location:** `Delete`, at the anchor `_logger.LogInformation(new EventId(2005, "SpoolDeleted"), "Spool removed from the inventory cache");`
- **Change:** Execute this log call only if `result` is `true`, in an `if` block with braces. The method still returns `result`.
- **Do not:** touch `UpdateSpool`; it contains an uncommitted user change.
- **Run:** the Core test command
- **Expected:** all 61 tests pass.
- **If it fails:** follow the stop rules.

## Final check and handover

Run both test commands. Expected: Core 61/61, Hosting 55/55.

Small models leave the changes uncommitted, report the changed files and check results, and stop. The reviewer follows "Final review" in `AGENTS.md`, including:

```powershell
git diff 4101f01c57625ed11d186d373029c7ce54b6f4fc -- NewUI/CelloManager.Core.Tests/SpoolDeletionLogTests.cs NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/SpoolRequestValidationTests.cs
```

This must print nothing.

`SpoolManager.cs` also contains the user's uncommitted change in `UpdateSpool`. Commit only the change in `Delete`, unless the user decides otherwise.

There are no manual UI checks: no page uses the changed calls yet.

## Completion checklist

- [x] Incomplete updates return 400: `IncompleteUpdate_ReturnsBadRequest`
- [x] Incomplete rename checks return 400: `IncompleteValidateModify_ReturnsBadRequest`
- [x] Complete requests still work: `CompleteRequest_ReturnsTheResultOfTheManager`
- [x] Only actual deletions are logged: `OnlyAnActualDeletionIsLogged`
- [x] The increment uses `[FromBody]`: `Increment_ReadsTheSpoolFromTheBody` and diff review
- [x] Existing Core and Hosting tests pass
