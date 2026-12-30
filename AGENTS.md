# Repository guide for agents

## Repository map

- `NewUI\CelloManager.UI` contains shared Blazor components, pages and layout using Flare UI.
- `NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client` is the Blazor WebAssembly client; `CelloManager.UI.Hosting` in the same directory is the ASP.NET Core web/API host.
- `NewUI\ColloManager.Services` defines shared domain models, service contracts and serialization; preserve the `ColloManager` spelling in paths and namespaces.
- `NewUI\CelloManager.Core` implements backend logic, repositories, database setup and background tasks. `Reimpl\CelloManager.legacy.zip` contains legacy application material.
- `CelloManager.slnx` is the current solution; it includes the xUnit test projects for Core, Services, UI (`NewUI\CelloManager.UI.Tests`, view models and components with bUnit) and Hosting.

## Website architecture

- The active host serves the WebAssembly client and API from the same origin. Server startup is in `CelloManager.UI.Hosting\Program.cs`; client startup and routing are in `CelloManager.UI.Hosting.Client\Program.cs` and `Routes.razor`. The latter discovers pages from `CelloManager.UI` and applies `MainLayout`.
- Tabs are always displayed centered. The global rule in the client's `wwwroot\client.css` does this for every horizontal `FlareTabs`; do not add per-page styles or left-aligned tabs.
- Client `ClientCoreConfig` wires scoped manager proxies and `HttpClient`, plus the singleton event API and error dispatcher. Server `AddBackEndServices` composes data, logic and compatibility modules; manager implementations and repositories are singletons, and `RepositoryStartUp` initializes repositories and drains database work on shutdown. Check lifetimes before changing registrations.
- The host exposes `/api/spool-manager`, `/api/spool-price-manager`, `/api/order-manager`, `/api/order-mail-manager`, `/api/import-file-manager`, `/api/Events` (SSE) and `/health`. Keep shared contracts, client proxies, server endpoints, JSON converters and event streams consistent when changing an API.
- Repositories use DynamicData caches and queued database operations; preserve persistence/cache ordering, error handling, subscription disposal and thread safety. UI components should follow nearby Blazor/Flare patterns and dispose subscriptions they own.
- `CrossSiteProtectionMiddleware` runs before everything else and rejects cross-origin writes and unknown host names (setting `TrustedHosts`). It only checks unsafe HTTP methods for their origin, so `GET` endpoints must never change state.
- Unmatched non-API routes fall back to the client shell for GET and HEAD and return 405 for other methods; unknown API/health routes return 404. The host rewrites the base element of the client `index.html` to match `PathBase`; keep that element active and its exact text unchanged. In-app navigation must use base-relative targets (`page`, not `/page`).
- The published PWA caches the static shell, not API/health requests; data and live events require the backend. Installation/service workers require HTTPS or localhost, so they are unavailable in the intranet deployment (see "Deployment constraints"). See `NewUI\CelloManager.UI.Hosting\README.md` for publishing and deployment details.

## UI development

- Build the interface primarily from Flare.Blazor components (`FlareStack`, `FlareText`, `FlareCard`, `FlareButton` and so on). Use plain HTML, custom CSS or custom components only where Flare offers nothing suitable.
- Before working with Flare components, read [.claude/skills/flare-blazor/SKILL.md](.claude/skills/flare-blazor/SKILL.md). Flare changes quickly; do not write its API from memory.
- Follow MVVM: validation and client-side data preparation (filtering, sorting, grouping, formatting, derived values) belong in the view model, not in `.razor` files or their code-behind. Views only render state, bind input and trigger commands. Client-side validation does not replace validation on the server.
- ReactiveUI connects view and view model. Views inherit from `ReactiveInjectableComponentBase<TViewModel>`; view models derive from `ViewModelBase`, expose state as reactive properties (`[Reactive]`, `[ObservableAsProperty]`) and actions as `[ReactiveCommand]`, and dispose their subscriptions through `CompositeDisposable`. Register new view models in `CelloManagerUI.Register`.
- Bind commands through the `CommandHelper` component. Pass its `IsDisabled` context value to `Disabled` and `OnExecute` to `OnClick`.
- Use the dashboard as the reference implementation: `Pages\Dashboard.razor` and `ViewModels\DashboardViewModel.cs` in `NewUI\CelloManager.UI`.

## Deployment constraints

This application runs exclusively on an intranet and cannot obtain an HTTPS certificate. Clients reach it over plain HTTP, usually by host name or IP address. Treat this as a fixed constraint, not as a gap to close.

- Every feature must work over plain HTTP from another machine. Do not add `UseHttpsRedirection`, HSTS, `Secure`-only cookies or anything else that requires TLS, and do not propose HTTPS as the solution to a problem.
- Browsers treat such an origin as an insecure context: service workers, PWA installation, `navigator.clipboard`, `crypto.subtle`, `crypto.randomUUID`, web push and camera access are unavailable. Do not depend on them; where one is a useful extra, detect it and provide a working fallback.
- The .NET runtime refuses to start without `crypto.subtle`, so the client's `index.html` defines an empty placeholder for it. Keep it before the Blazor script, do not enable `BlazorWebAssemblyInterpreterPgo`, and do not detect cryptography by the existence of `crypto.subtle`; use `isSecureContext`.
- `localhost` counts as a secure context, so a successful test there does not prove that a browser feature works in deployment. Check such features through a non-`localhost` HTTP address.
- Browsers omit `Sec-Fetch-*` headers and do not use HTTP/2 over plain HTTP. Security checks must not rely on those headers alone, and each open SSE stream takes one of the few HTTP/1.1 connections per host.
- Traffic is unencrypted and the intranet is not a substitute for security: keep the cross-site protection, input validation and path restrictions, do not send secrets to or from the client, and do not design features that assume public internet exposure.

## Data safety

- `DataModule` configures SQLite `spools.db` and EverTask `tasks.db` under `DataOperationManager.DatabaseDic`. The host setting `DatabaseDirectory` (for example `--DatabaseDirectory=C:\Temp\cello`) redirects both. Host tests must use `IsolatedHostFactory`, which sets it to a temporary directory; never start the host from a plain `WebApplicationFactory`. Legacy compatibility code also refers to `%LOCALAPPDATA%\Tauron\CelloManager\App.db`; treat all user databases as production data.
- Clients may import files by path. Resolve every such path through `ImportFileResolver` (setting `Import:AllowedDirectories`, default `Documents\CelloManager\Import`) before touching the file system.
- Do not open, replace, delete or migrate a real user database during development/tests unless explicitly required and safely backed up. Use disposable databases for persistence tests and preserve EF migration history: the active migrations are in `Reimpl\CelloManager.Data\Migrations`, those in `NewUI\CelloManager.Core\Migrations` belong to the legacy database.
- The launch profile of the host sets `DatabaseDirectory` to `C:\Temp\cello`. Arguments after `--` replace the arguments of the profile, and `--no-launch-profile` or starting the built program bypasses it; the host then opens the real databases. Always pass `--DatabaseDirectory` explicitly.

## SDK and useful commands

`global.json` requests .NET SDK `11.0.100` with `latestMajor` roll-forward and prereleases allowed. Run from the repository root in PowerShell; confirm the SDK and required workloads first.

```powershell
dotnet --info
dotnet build .\CelloManager.slnx
dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj
dotnet run --project .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj -- --DatabaseDirectory=C:\Temp\cello
dotnet test .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

The solution and Core project reference `Reimpl\CelloManager.Data\CelloManager.Data.csproj`, which is present and builds; it is an active dependency despite its location.

## Change guidance

- Before planning or implementing a feature that adds or changes a service, read [docs/service-specification.md](docs/service-specification.md). It describes the path from the shared contract to the client; update it when that path changes.
- Specifications of individual features are in `docs/features/`, one file per feature. Before changing a feature, read its specification if one exists. Its `Status` line decides how to read it: only `implemented` describes existing behavior, except for requirements marked `(draft)` or `(approved)`; `draft` and `approved` describe something that is not, or not fully, built. When a change alters specified behavior, update the specification in the same commit. See "Feature specifications" in [Plan.md](Plan.md) for when and how to write one.
- If JetBrains Rider MCP tools are available, read [.agents/skills/jetbrains-rider/SKILL.md](.agents/skills/jetbrains-rider/SKILL.md) before using them.
- When preparing an implementation plan, follow [Plan.md](Plan.md) for granular steps, acceptance criteria and verification.
- Follow surrounding C#/Razor conventions; nullable reference types are enabled, and C# generally uses file-scoped namespaces, four-space indentation and braces.
- Keep changes focused; inspect callers and tests before changing startup, service lifetimes, database behavior or UI workflows. Do not overwrite unrelated user changes.
- Before finishing, inspect the diff and run the narrowest meaningful build or tests; report existing configuration blockers separately. Documentation-only changes do not require a build.

## Final review

Whoever reviews and commits a completed change (the user, a stronger model, or the implementing model itself if it commits directly) works through these steps in order. Models that hand over their changes under "Commits" skip this section.

1. Check the Windows integrity level of the repository folder. Sandboxed tools can leave it at `Low`; programs started from `bin` then run with restricted rights, `dotnet test` aborts with `Win32Exception (5)` and tests cannot write to `%TEMP%`. Run from the repository root in PowerShell:

   ```powershell
   icacls . | Select-String 'Low Mandatory Level|Niedrige Verbindlichkeitsstufe'
   ```

   No output means that nothing needs to be done. Otherwise reset the level to medium, run the check again and mention the reset in the report:

   ```powershell
   icacls . /setintegritylevel '(OI)(CI)M'
   ```

   Change only the repository folder. If the reset fails or the level is still low, stop and report it.
2. If the plan has acceptance tests, check that they are unchanged since the commit recorded in the plan. The command must print nothing; otherwise stop and report the difference:

   ```powershell
   git diff <acceptance-test-commit> -- <protected test files>
   ```

3. Inspect the complete diff against the task or plan. Check that no `NotImplementedException` stub from the plan remains, that the code does not merely special-case the test data, and that any other new tests fail without the fix.
4. Run the acceptance tests and the other relevant tests in the repository. Name any problem to the user before continuing.
5. If the change completes a feature specified in `docs/features/`, check that the specification matches the result and set its status to `implemented`, or remove the marks from the completed requirements of an extension; keep `approved` while requirements are still missing. Include it in the commit.
6. Move a completed plan to `plans/done/` and commit it together with the changes according to "Commits". If the plan used a task branch, then merge it into the base branch named in the plan and delete the local task branch with `git branch -d`, never with `-D`; if Git refuses, keep the branch and report it. If a copy of the plan exists outside `plans/`, for example in the repository root, check that it contains nothing that is missing from the moved plan, then delete it and remove it from the Git index. Never commit that copy.
7. List the plan's manual UI checks in the report. The user performs them and starts a new plan if changes are needed; they do not block the previous steps.

## Commits

- Exception for small models (such as Qwen3.5-9B or other small local models): do not commit. Leave the completed changes uncommitted in the working tree, report the changed files and the check results, and stop. The user or a stronger model reviews the diff and commits it.
- Exception for Claude Sonnet when it implements a plan from `plans/`: do not commit, merge or move the plan, even if the plan contains a commit command. Run the plan's checks, leave the changes uncommitted on the task branch, report the changed files and the check results, and stop. The user or a stronger model such as Claude Opus does the final review and commits. Without a plan, Sonnet commits like all other models.
- In all other cases, models commit completed and verified changes directly, without waiting for a separate request. Include only files that belong to the task; leave unrelated user changes, including already staged ones, out of the commit.
- Exception for planners: commit acceptance tests that still fail, together with their stubs, only on the local task branch described in [Plan.md](Plan.md). Say in the commit message that the implementation is pending. Commit the finished plan separately as described there.
- The commit message must describe the changes and note which AI made them, including the model, for example as a trailer: `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- Do not push unless the user asks.

## Language
- All code identifiers, commit messages, and comments in English.
- Respond to the user in German.
- Explain plans and progress in German.
- Write all text that users see in German, including validation and error messages.
- Write feature specifications in `docs/features/` in German; plans and all other repository documentation are in English.

## Code Conventions
- Use constructor injection (no field injection)
- Keep functions under 40 lines
- Every C# file in a test project, including helpers and fakes, must begin with the comment `// ReSharper disable All` as its first line
