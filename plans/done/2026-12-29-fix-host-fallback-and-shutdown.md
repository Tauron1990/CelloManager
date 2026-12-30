# Restrict the SPA fallback and shut down without delay

- **Status:** done
- **Implementer:** small local model (such as Qwen3.5-9B) or stronger. The concurrent code in step 2 is given and tested.

## Goal

The host stops promptly even if browsers are connected to the event stream. Writing requests to unknown addresses no longer receive the client page with status 200.

## Cause

- The fallback in `Program.cs` does not check the HTTP method.
- Kestrel waits for open requests during the shutdown, up to the default limit of 30 seconds. `EventsApiHelper` ends a stream only when the browser disconnects.

## Acceptance criteria

| Case | Result |
|---|---|
| POST, PUT, PATCH or DELETE to an address outside the API, also below `PathBase` | 405, header `Allow: GET, HEAD`, empty body |
| GET or HEAD to such an address | 200, client page, as before |
| POST to an unknown API route | 404, as before |
| Shutdown with two open event streams | Both streams end without a connection error and the host stops within 8 seconds |

405 instead of 404, because the address exists for GET.

## Scope

- **Modify:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Program.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/EventsApiHelper.cs`, `AGENTS.md`
- **Unchanged:** API routes, `/health`, event contents, the client and its reconnect behavior, the shutdown timeout.
- **Out of scope, report only:** a browser that stops reading while its connection stays open can still delay the shutdown until the 30-second limit.

## Assumptions and blockers

- Confirmed: `IHostApplicationLifetime` is a framework service and needs no registration. Its namespace `Microsoft.Extensions.Hosting` is an implicit using of the host project.
- Confirmed: `EventsApiHelper` is only created by dependency injection.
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

- **Task branch / base branch:** `task/fix-host-fallback-and-shutdown` / `UI_Rewrite`
- **Commit:** `2c52d2b70a468d4793b64b00e462a21a93e20d46`
- **Protected files:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/SpaFallbackMethodTests.cs`, `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/EventStreamShutdownTests.cs`
- **Expected before the implementation:** Hosting 8 failed, 38 passed, 46 in total (7 times 200 instead of 405, one `TimeoutException`). Core 60/60 passed.

| Test | Covers |
|---|---|
| `OtherMethods_AreNotAllowed` (7 cases) | Writing methods |
| `GetAndHead_ReturnTheClientShell` (3 cases, regression guard) | GET and HEAD |
| `UnknownApiRoutes_StayNotFoundForWrites` (2 cases, regression guard) | API routes |
| `OpenEventStreams_EndCleanlyAndDoNotDelayTheShutdown` | Shutdown, with a real Kestrel server on a free port |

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
git switch task/fix-host-fallback-and-shutdown
git branch --show-current
git status --short
```

Expected: `task/fix-host-fallback-and-shutdown` and exactly these three entries, which are user changes and stay untouched:

- `AD "CelloManager.sln - Kopie.DotSettings"`
- ` M NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (a null check at the start of `UpdateSpool`)
- `AD NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`

If `git switch` refuses, stop and report. Then run both test commands and expect the results above.

## Steps

### [x] Step 1: Allow only GET and HEAD in the fallback

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Program.cs` (modify)
- **Location:** insert before the anchor `IFileInfo indexFile = app.Environment.WebRootFileProvider.GetFileInfo("index.html");`
- **Change:** If the request method is neither GET nor HEAD, set the status to `StatusCodes.Status405MethodNotAllowed`, set the `Allow` header to `GET, HEAD` and return without a body. Use `HttpMethods.IsGet` and `HttpMethods.IsHead`.
- **Follow the pattern in:** the preceding `if` block for `/api` and `/health` in the same file
- **Do not:** move the check before the `/api` block; unknown API routes must stay 404.
- **Run:** the Hosting test command
- **Expected:** only `OpenEventStreams_EndCleanlyAndDoNotDelayTheShutdown` still fails.
- **If it fails:** follow the stop rules.

### [x] Step 2: End the event streams when the host stops

- **File:** `NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/EventsApiHelper.cs` (modify)
- **Read first:** `NewChannel`
- **Location:**
  - Primary constructor, at the anchor `ISpoolPriceManager spoolPriceManager, IOrderManager orderManager)`: add the last parameter `IHostApplicationLifetime lifetime`.
  - `NewChannel`: insert the critical code after the anchor line `cancellationToken.Register(chan => ((Channel<SseItem<string>>)chan!).Writer.TryComplete(), channel);`
- **Critical code:**
  ```csharp
  // Kestrel waits for open requests during the shutdown, so the stream has to end by itself.
  CancellationTokenRegistration stopping = lifetime.ApplicationStopping.Register(() =>
  {
      subscription.Dispose();
      channel.Writer.TryComplete();
  });
  cancellationToken.Register(() => stopping.Dispose());
  ```
- **Do not:** omit the last line; otherwise every closed browser connection stays in memory until the host stops. Do not pass a token linked to `ApplicationStopping` to `ReadAllAsync`; the stream would then end with an exception. Do not shorten the shutdown timeout; it also protects pending database writes.
- **Run:** the Hosting test command
- **Expected:** all 46 tests pass.
- **If it fails:** follow the stop rules.

### [x] Step 3: Update the repository guide

- **File:** `AGENTS.md` (modify)
- **Location:** replace the anchor `Unmatched non-API routes fall back to the client shell; unknown API/health routes return 404.`
- **Change:** Replace it with `Unmatched non-API routes fall back to the client shell for GET and HEAD and return 405 for other methods; unknown API/health routes return 404.`
- **Run:** `git diff --stat`
- **Expected:** `AGENTS.md` is listed with one changed line.
- **If it fails:** follow the stop rules.

## Final check and handover

Run both test commands. Expected: Core 60/60, Hosting 46/46.

Small models leave the changes uncommitted, report the changed files and check results, and stop. The reviewer follows "Final review" in `AGENTS.md`, including:

```powershell
git diff 2c52d2b70a468d4793b64b00e462a21a93e20d46 -- NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/SpaFallbackMethodTests.cs NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/EventStreamShutdownTests.cs
```

This must print nothing.

There are no manual UI checks: the client page and the events keep their behavior.

## Completion checklist

- [x] Writing methods return 405: `OtherMethods_AreNotAllowed`
- [x] GET and HEAD still return the client page: `GetAndHead_ReturnTheClientShell`
- [x] Unknown API routes still return 404: `UnknownApiRoutes_StayNotFoundForWrites`
- [x] Open event streams do not delay the shutdown: `OpenEventStreams_EndCleanlyAndDoNotDelayTheShutdown`
- [x] The registration is released when a browser disconnects: diff review of step 2
- [x] Existing Core and Hosting tests pass
