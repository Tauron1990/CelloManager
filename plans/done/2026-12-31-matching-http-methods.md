# Matching HTTP methods for the API

- **Status:** `ready`
- **Recommended implementer:** Sonnet, because the change is mechanical, every design decision is made and acceptance tests cover the behavior.
- **Goal:** Endpoints that change or delete data use `PATCH`, `PUT` or `DELETE` instead of `POST`; server and client proxies agree. Users notice no difference.
- **Specification:** none; no feature specification names methods or routes.

## Decisions

| Endpoint | Before | After | Reason |
|---|---|---|---|
| `/api/spool-manager/delete` | `POST`, spool as body | `DELETE /delete/{spool}`, id in the route, no body | Deletes. Only the id is used, and a body of `DELETE` has no defined meaning |
| `/api/spool-manager/update` | `POST` | `PATCH`, same body | Books the difference of the amount, so repeating it changes the result; `PUT` must be idempotent |
| `/api/spool-price-manager/update` | `POST` | `PUT`, same body | Replaces the whole record; idempotent |
| `/api/order-mail-manager/settings` | `POST` | `PUT`, same body | Replaces the whole settings; idempotent |

Unchanged, because the method already fits:

- `GET`, only reads: `Events`, `exist`, `can-delete/{spool}`, `export`, `price/{name}`, `create/{orderId}` of the order mail (renders the mail, stores nothing), `content`.
- `POST`, creates or triggers an action: `create`, `import`, `legacy-import`, `decrement`, `increment`, `place-order`, `compled`, `check`, `install`.
- `POST`, checks a request body without changing state: `validate`, `validate-modify`.

The former `POST` routes are removed without a transition: client and server are delivered together, and an outdated page reloads itself after an update (R19 in `docs/features/auto-update.md`).

## Acceptance criteria

1. `DELETE /api/spool-manager/delete/{id}` passes the id to `ISpoolManager.Delete` and answers 200 with `true` or `false`; an invalid id gives 400.
2. `PATCH /api/spool-manager/update`, `PUT /api/spool-price-manager/update` and `PUT /api/order-mail-manager/settings` accept a complete body with 200 and reject an incomplete one with 400.
3. `POST` to these four paths gives 405 and changes nothing.
4. The new methods are rejected with 403 for a foreign origin.
5. The client proxies reach every endpoint (`ClientRegistration_ReachesEveryRoute`, `SpoolPriceApiTests`, `OrderMailApiTests`).
6. All other tests keep their baseline result.

## Scope

- Contract: `Src/ColloManager.Services/Logic/Foil/SpoolManager/ISpoolManager.cs`
- Core: `Src/CelloManager.Core/Logic/Foil/SpoolManager.cs`, `Src/CelloManager.Core/Data/SpoolRepository.cs`
- Host, in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services`: `SpoolManagerApi.cs`, `SpoolPriceManagerApi.cs`, `OrderMailManagerApi.cs`
- Client, in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core`: `ISpoolManagerApi.cs`, `SpoolManagerApi.cs`, `ISpoolPriceManagerApi.cs`, `IOrderMailManagerApi.cs`
- UI: `Src/CelloManager.UI/ViewModels/Foil/FoilEditorViewModel.cs`
- Tests named in the steps; `docs/service-specification.md`
- Unchanged: route names, request bodies other than that of the deletion, response codes, the mutation gate and database-before-cache order, `SpoolRepository.Delete(PendingOrder)`, `CrossSiteProtectionMiddleware`. No changelog entry, because users see no difference.

## Assumptions and blockers

Confirmed: `Observables.RestAPI` 1.0.0 has `PutAttribute`, `PatchAttribute` and `DeleteAttribute`; `EntityId` binds from a route (`can-delete/{spool}`). No blockers.

## Rules for this task

- Do not commit, push, merge or move this plan. Leave the changes uncommitted.
- Never start the host and never open a real user database. The tests use disposable databases.
- Every C# file in a test project begins with `// ReSharper disable All`. Identifiers and comments are in English. Functions stay under 40 lines.
- Follow the surrounding code style (`if(` without a space, four spaces, file-scoped namespaces) and keep the encoding and line endings of each file.

## Acceptance tests

- Task branch `task/http-methods`, base branch `develop`.
- Commit `693edebe89e320e6683381a7e9483e143515472a`; protected file `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/HttpMethodTests.cs`.

| Test | Criterion | Before |
|---|---|---|
| `Delete_TakesTheIdFromTheRouteAndReturnsTheResult` (2 cases), `DeleteWithInvalidId_ReturnsBadRequest` | 1 | fail with 404 |
| `PatchedSpool_ReachesTheManager`, `ReplacedValues_AreAcceptedWithPut` (2), `IncompleteChange_ReturnsBadRequest` (3) | 2 | fail with 405 |
| `FormerPost_IsNotAllowed` (4) | 3 | fail with 200 or 404 |
| `ForeignOrigin_MayNotChangeAnything` (4) | 4 | pass (regression guard) |

## Preflight

- `git branch --show-current` prints `task/http-methods`; `git status --short` prints nothing.
- Baseline: Services 37, Core 287 and UI 222 tests pass; Hosting has 209 tests, of which exactly the 13 cases above fail.

### [x] Step 1: Delete a spool by its id

- **Files (modify):** `ISpoolManager.cs`, `SpoolRepository.cs`, Core `SpoolManager.cs`, host `SpoolManagerApi.cs`, client `ISpoolManagerApi.cs` and `SpoolManagerApi.cs`, `FoilEditorViewModel.cs`, `Src/CelloManager.UI.Tests/FakeSpoolManager.cs`, `Src/CelloManager.Core.Tests/JsonImportValidationTests.cs`, `SpoolDeletionLogTests.cs`, `SpoolRenameOrderTests.cs`, `SpoolUpdateTests.cs` in the same folder, `SpoolManagerContractTests.cs` and `CrossSiteProtectionTests.cs` in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests`
- **Change:**
  - `ISpoolManager`: `Task<bool> Delete(EntityId spool);` replaces `Delete(SpoolData model)`. The core manager passes the id on and logs as before.
  - `SpoolRepository`: `Delete(EntityId id)` replaces `Delete(SpoolData data)`. Inside the gate it looks up the stored spool; if there is none or `_spoolOperator.Remove` returns `false`, it returns `false`; otherwise it removes the key from `_spools` and returns `true`.
  - Host: `api.MapDelete("/delete/{spool}", Delete);` replaces the `MapPost`. The handler takes `[FromRoute] EntityId spool` and returns `Task<bool>` like `CanDelete`; its body check is dropped. Keep `IncompleteSpool`, which `RunDecrement` and `RunIncrement` still use.
  - Client: `[Delete("/delete/{spool}")] Task<bool> Delete(EntityId spool);`, and the proxy passes the id on.
  - `FoilEditorViewModel.ConfirmDelete` passes `original.Id`.
  - `FakeSpoolManager.Delete(EntityId spool)` adds the stored spool to `Deleted`; the type of `Deleted` stays.
  - Core tests: pass the `Id` of the spool in every call of `manager.Delete` and `context.Spools.Delete`.
  - `SpoolManagerContractTests`: remove `"delete"` from the routes of `IncompleteSpools` and the `"delete"` case of `CompleteRequest_ReachesTheManager`, and pass `spool.Id` in `ClientRegistration_ReachesEveryRoute`. Keep the `/api/spoolmanager/delete` case of `RemovedRoute_ReturnsNotFound`.
  - `CrossSiteProtectionTests.ForeignOrigin_MayNotWrite`: remove `/api/spool-manager/delete` from the paths; `HttpMethodTests` covers it.
- **Follow the pattern in:** `docs/service-specification.md`, section 5, `Delete`; host `SpoolManagerApi.CanDelete`
- **Do not:** look up the spool in the manager or the endpoint. Outside the gate the result can be outdated.
- **Run:** `dotnet test .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj`
- **Expected:** both deletion tests and the deletion case of `FormerPost_IsNotAllowed` pass; nine cases of `HttpMethodTests` still fail; nothing else fails.

### [x] Step 2: Change with PATCH and PUT

- **Files (modify):** host `SpoolManagerApi.cs`, `SpoolPriceManagerApi.cs`, `OrderMailManagerApi.cs`; client `ISpoolManagerApi.cs`, `ISpoolPriceManagerApi.cs`, `IOrderMailManagerApi.cs`; in the Hosting tests `SpoolManagerContractTests.cs`, `SpoolRequestResultTests.cs`, `SpoolRequestValidationTests.cs`, `SpoolPriceApiTests.cs`, `OrderMailApiTests.cs`
- **Change:**
  - `/api/spool-manager/update`: `MapPatch` and `[Patch("/update")]`. Add the comment `// Not PUT: the update books the difference of the amount, so repeating it changes the result.` above the `MapPatch` line.
  - `/api/spool-price-manager/update`: `MapPut` and `[Put("/update")]`.
  - `/api/order-mail-manager/settings`: `MapPut` and `[Put("/settings")]`.
  - Tests that send raw requests to these three routes use the new method. In `SpoolManagerContractTests`, `SpoolRequestResultTests` and `SpoolRequestValidationTests` the method depends on the route: `PATCH` for `update`, otherwise `POST`. Rename helpers whose name says `Post` if they no longer only post. Assertions and test data stay unchanged.
- **Run:** the command of step 1
- **Expected:** all tests pass.

### [x] Step 3: Documentation

- **Files (modify):** `docs/service-specification.md`
- **Change:**
  - Section 7, sample endpoint: `MapPut("/save", Save)` and `MapDelete("/delete/{id}", Delete)`. Section 9, sample interface: `[Put("/save")]` and `[Delete("/delete/{id}")]`.
  - Replace the bullet that starts with `` `GET` only reads `` by a bullet that says: `GET` only reads, because the cross-site protection does not check it; `POST` creates, triggers an action or checks a request body; `PUT` replaces a whole record and must be idempotent; `PATCH` changes a record in any other way, for example by a difference; `DELETE` deletes and takes the id from the route, without a body.
- **Run:** `git diff --check`
- **Expected:** no output.

### [x] Step 4: All tests

- **Run:** `dotnet build .\CelloManager.slnx`, then in parallel with `--no-build` the test projects `ColloManager.Services.Tests`, `CelloManager.Core.Tests`, `CelloManager.UI.Tests` and `CelloManager.UI.Hosting.Tests`
- **Expected:** no build error and no new warning; no failing test; Services 37, Core 287 and UI 222 tests.

## Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## UI checks (main session)

- In a browser against a disposable database: create a foil, change it, delete it, store a price and save the settings of the order mail. Expected: each succeeds with the new method and no error appears.

## Handover

Leave the changes uncommitted, report the changed files and the result of every check, and stop. Commit message for the reviewer:

```text
Use matching HTTP methods in the API

Spools are deleted with DELETE and their id in the route, updated with
PATCH, and prices and order mail settings are replaced with PUT. The
former POST routes are gone.

Co-Authored-By: Claude Sonnet <noreply@anthropic.com>
```

## Completion checklist

- [x] Criteria 1 to 4: `HttpMethodTests`
- [x] Criterion 5: `SpoolManagerContractTests`, `SpoolPriceApiTests`, `OrderMailApiTests`
- [x] Criterion 6: step 4
