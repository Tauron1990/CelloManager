# Repository guide for agents

## Repository map

- `Src\CelloManager.UI` contains shared Blazor components, pages and layout using Flare UI.
- `Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Client` is the Blazor WebAssembly client; `CelloManager.UI.Hosting` in the same directory is the ASP.NET Core web/API host, which also runs the user interface on the first visit.
- `Src\ColloManager.Services` defines shared domain models, service contracts and serialization; preserve the `ColloManager` spelling in paths and namespaces.
- `Src\CelloManager.Data` contains the EF Core database model and the active migrations.
- `Src\CelloManager.Core` implements backend logic, repositories, database setup and background tasks.
- `scripts\deployment` contains the start scripts for Windows (`CelloManager starten.cmd`) and Linux (`cellomanager-starten.sh`, POSIX `sh`) and the template of the systemd user service (`cellomanager.service`). `scripts\New-Release.ps1` copies the files of each system to the top of its release ZIP, beside `Versionen\<number>` with the host; `dotnet publish` does not include them. Keep the script for Windows a plain ASCII batch file: Bitdefender quarantined an earlier PowerShell version. Keep the two files for Linux plain ASCII with LF line ends. `scripts\Test-LinuxRelease.sh` checks a finished Linux ZIP on Linux or in WSL, with disposable folders. The root `README.md` is the German user guide, which the release script copies as `LIESMICH.txt`, so keep it readable as plain text (no tables, no HTML).
- `CelloManager.slnx` is the current solution; it includes the xUnit test projects for Core, Services, UI (`Src\CelloManager.UI.Tests`, view models and components with bUnit) and Hosting.

## Website architecture

- The active host serves the WebAssembly client and API from the same origin. Server startup is in `CelloManager.UI.Hosting\Program.cs`; client startup and routing are in `CelloManager.UI.Hosting.Client\Program.cs` and `Routes.razor`. The latter discovers pages from `CelloManager.UI` and applies `MainLayout`.
- The render mode is `InteractiveAuto` without prerendering: until a browser has the WebAssembly files of the current version, the user interface runs on the server over a SignalR circuit; after the next page load it runs in the browser. `ClientApplication.cs` in the host sets this up, `Components\App.razor` is the page. Everything in `CelloManager.UI` must therefore work in both places:
  - On the server one process serves many browsers. State of a user interface must be scoped, never singleton or static.
  - There the managers are the shared back-end singletons, which send from any thread. View models must pass every stream of a manager through `ObserveOnUserInterface()` before using it.
  - `ErrorDispatcher` is scoped in the host. The back end uses its own, registered with the key `BackEndExtensions.ServiceKey`.
  - Do not use browser APIs outside JavaScript interop, and do not assume that the local time is that of the browser.
- Tabs are always displayed centered. The global rule in the client's `wwwroot\client.css` does this for every horizontal `FlareTabs`; do not add per-page styles or left-aligned tabs.
- Client `ClientCoreConfig` wires scoped manager proxies and `HttpClient`, plus the singleton event API and error dispatcher. Server `AddBackEndServices` composes data, logic and compatibility modules; manager implementations and repositories are singletons, and `RepositoryStartUp` initializes repositories and drains database work on shutdown. Check lifetimes before changing registrations.
- The host exposes `/api/spool-manager`, `/api/spool-price-manager`, `/api/order-manager`, `/api/order-level-manager`, `/api/stock-history-manager`, `/api/order-mail-manager`, `/api/mail-template-manager`, `/api/document-manager`, `/api/import-file-manager`, `/api/update-manager`, `/api/feedback-manager`, `/api/job-manager`, `/api/database-care-manager`, `/api/https-manager`, `/api/Events` (SSE) and `/health`. Keep shared contracts, client proxies, server endpoints, JSON converters and event streams consistent when changing an API.
- Repositories use DynamicData caches and queued database operations; preserve persistence/cache ordering, error handling, subscription disposal and thread safety. UI components should follow nearby Blazor/Flare patterns and dispose subscriptions they own.
- `CrossSiteProtectionMiddleware` runs before everything else except `FeedbackAccessMiddleware` and `UseForwardedHeaders`, and rejects cross-origin writes and unknown host names (setting `TrustedHosts`). It checks unsafe HTTP methods and WebSocket connections for their origin, so other `GET` endpoints must never change state.
- `FeedbackAccessMiddleware` must stay before `UseForwardedHeaders`, because only the address of the connection proves the PC of the server, and the result reaches a circuit as a claim of its user. For the same reason circuits use only WebSockets (`ClientApplication.cs`): with long polling a plain `GET` from the PC of the server would replace the user of a foreign circuit.
- `HttpAccessMiddleware` must stay after the path base and before routing, static files and all endpoints. Once the operator has closed HTTP for other computers, it answers their unencrypted requests only with a notice page, the root certificate and `/health`, and it ends their open requests, event streams and circuits at the moment of closing. It recognizes encryption by the TLS feature of the connection, never by `Request.IsHttps`, because a client can set that with a forwarded header.
- Unmatched non-API routes return the page from `App.razor` for GET and HEAD and 405 for other methods; unknown API/health routes return 404. The base element of the page follows `PathBase`. The client's `index.html` is only the offline shell of the service worker and the page of a standalone client; it repeats the elements of `App.razor`, so change both together. In-app navigation must use base-relative targets (`page`, not `/page`).
- The published PWA caches the static shell, not API/health requests; data and live events require the backend. Installation/service workers require HTTPS with a trusted certificate or localhost, so they are unavailable to other computers in the default deployment over plain HTTP (see "Deployment constraints"). See `Src\CelloManager.UI.Hosting\README.md` for publishing and deployment details.

## UI development

- Build the interface primarily from Flare.Blazor components (`FlareStack`, `FlareText`, `FlareCard`, `FlareButton` and so on). Use plain HTML, custom CSS or custom components only where Flare offers nothing suitable.
- Before working with Flare components, read [.claude/skills/flare-blazor/SKILL.md](.claude/skills/flare-blazor/SKILL.md). Flare changes quickly; do not write its API from memory.
- Follow MVVM: validation and client-side data preparation (filtering, sorting, grouping, formatting, derived values) belong in the view model, not in `.razor` files or their code-behind. Views only render state, bind input and trigger commands. Client-side validation does not replace validation on the server.
- ReactiveUI connects view and view model. Views inherit from `ReactiveInjectableComponentBase<TViewModel>`; view models derive from `ViewModelBase`, expose state as reactive properties (`[Reactive]`, `[ObservableAsProperty]`) and actions as `[ReactiveCommand]`, and dispose their subscriptions through `CompositeDisposable`. Register new view models in `CelloManagerUI.Register`.
- Bind commands through the `CommandHelper` component. Pass its `IsDisabled` context value to `Disabled` and `OnExecute` to `OnClick`.
- Use the dashboard as the reference implementation: `Pages\Dashboard.razor` and `ViewModels\DashboardViewModel.cs` in `Src\CelloManager.UI`.
- Sort `Components` and `ViewModels` into the areas of the server (`Databases`, `Feedback`, `Foil`, `Https`, `Jobs`, `Logging`, `Mails`, `Updates`); `Theme` exists only in the UI. The namespace follows the folder. Whatever belongs to no single area, such as `ViewModelBase`, `CommandHelper` and the view models of the dashboard and the options page, stays at the top level. Add a new area to `_Imports.razor`; otherwise Razor renders its components as unknown elements with only the warning RZ10012.

## Deployment constraints

This application runs exclusively on an intranet. By default it has no certificate, and clients reach it over plain HTTP, usually by host name or IP address. Treat this as a fixed constraint, not as a gap to close. HTTPS is an option of the operator ([docs/features/https.md](docs/features/https.md)), never a requirement.

- Every feature must work over plain HTTP from another machine. Do not add `UseHttpsRedirection`, HSTS, `Secure`-only cookies or anything else that requires TLS, and do not propose HTTPS as the solution to a problem. This also applies while the operator has turned HTTPS on.
- Tests and agents never add a certificate to a certificate store, not even to that of the current user.
- Browsers treat such an origin as an insecure context: service workers, PWA installation, `navigator.clipboard`, `crypto.subtle`, `crypto.randomUUID`, web push and camera access are unavailable. Do not depend on them; where one is a useful extra, detect it and provide a working fallback.
- The .NET runtime refuses to start without `crypto.subtle`, so `App.razor` and the client's `index.html` define an empty placeholder for it. Keep it before the Blazor script, do not enable `BlazorWebAssemblyInterpreterPgo`, and do not detect cryptography by the existence of `crypto.subtle`; use `isSecureContext`.
- `localhost` counts as a secure context, so a successful test there does not prove that a browser feature works in deployment. Check such features through a non-`localhost` HTTP address.
- Browsers omit `Sec-Fetch-*` headers and do not use HTTP/2 over plain HTTP. Security checks must not rely on those headers alone, and each open SSE stream takes one of the few HTTP/1.1 connections per host.
- Traffic is unencrypted and the intranet is not a substitute for security: keep the cross-site protection, input validation and path restrictions, do not send secrets to or from the client, and do not design features that assume public internet exposure.

## Data safety

- `DataModule` configures SQLite `spools.db` and EverTask `tasks.db` under `DataOperationManager.DatabaseDic`. The host setting `DatabaseDirectory` (for example `--DatabaseDirectory=C:\Temp\cello`) redirects both. Host tests must use `IsolatedHostFactory`, which sets it to a temporary directory; never start the host from a plain `WebApplicationFactory`. `StartScriptTests` start the real script and real hosts in disposable folders with an explicit `--DatabaseDirectory`; they are skipped while another CelloManager runs. `LinuxStartScriptTests` run the start script for Linux, on Windows in WSL, with only small scripts in place of the server. On Linux, including WSL, the default folder of the databases is `~/.config/Tauron/CelloManager`. Legacy compatibility code also refers to `%LOCALAPPDATA%\Tauron\CelloManager\App.db`; treat all user databases as production data.
- Clients may import files by path. Resolve every such path through `ImportFileResolver` (setting `Import:AllowedDirectories`, default `Documents\CelloManager\Import`) before touching the file system.
- Do not open, replace, delete or migrate a real user database during development/tests unless explicitly required and safely backed up. Use disposable databases for persistence tests and preserve EF migration history: the active migrations are in `Src\CelloManager.Data\Migrations`, those in `Src\CelloManager.Core\Migrations` belong to the legacy database.
- The launch profile of the host sets `DatabaseDirectory` to `C:\Temp\cello`. Arguments after `--` replace the arguments of the profile, and `--no-launch-profile` or starting the built program bypasses it; the host then opens the real databases. Always pass `--DatabaseDirectory` explicitly. The same applies to `scripts\deployment\CelloManager starten.cmd` and `scripts\deployment\cellomanager-starten.sh`, which pass their arguments to the host.
- Register every database of the server as `ServerDatabase` in `DataModule`, so that the nightly care includes it. Work in the background that must not run beside a compaction registers itself in `BackgroundWork`.

## SDK and useful commands

`global.json` requests .NET SDK `11.0.100` with `latestMajor` roll-forward and prereleases allowed. Run from the repository root in PowerShell; confirm the SDK and required workloads first.

```powershell
dotnet --info
dotnet build .\CelloManager.slnx
dotnet build .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj
dotnet run --project .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj -- --DatabaseDirectory=C:\Temp\cello
dotnet test .\Src\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test .\Src\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test .\Src\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test .\Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
dotnet test --solution .\CelloManager.slnx
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\New-Release.ps1
```

`dotnet test --solution` builds once and runs all four test projects at the same time, in about 40 seconds instead of one after the other. It writes more than 1 MB, so redirect the output to a file and read only the summary at its end and the lines that begin with `fehlerhaft`.

The solution and Core project reference `Src\CelloManager.Data\CelloManager.Data.csproj`.

## Change guidance

- Before planning or implementing a feature that adds or changes a service, read [docs/service-specification.md](docs/service-specification.md). It describes the path from the shared contract to the client; update it when that path changes.
- Specifications of individual features are in `docs/features/`, one file per feature. Before changing a feature, read its specification if one exists. Its `Status` line decides how to read it: only `implemented` describes existing behavior, except for requirements marked `(draft)` or `(approved)`; `draft` and `approved` describe something that is not, or not fully, built. When a change alters specified behavior, update the specification in the same commit. See "Feature specifications" in [specification.md](docs/workflow/specification.md) for when and how to write one.
- `docs/features/jobs.md` is long. For one of the steps in its section "Reihenfolge der Umsetzung", do not read the whole file. List the headings with their line numbers first, then read:
  - "Ziel", "Fehler- und Grenzfälle", "Daten", "Abgrenzung", "Entscheidungen", "Reihenfolge der Umsetzung" and "Offene Fragen";
  - the parts of "Verhalten" and "Anforderungen" that belong to the step, to the steps it needs (column "Braucht") and to the existing behavior it changes.

  Then search the file for the numbers of the requirements of the step, and read every other place that mentions them or that they refer to. Read the whole file when the specification itself is extended or when a cross-reference stays unclear.
- If JetBrains Rider MCP tools are available, read [.agents/skills/jetbrains-rider/SKILL.md](.agents/skills/jetbrains-rider/SKILL.md) before using them.
- When preparing an implementation plan, follow phases 2 to 4 in [planning.md](docs/workflow/planning.md), and [Plan.md](Plan.md) for granular steps, acceptance criteria and verification.
- Add every user-visible change to the `Unveröffentlicht` section of [CHANGELOG.md](CHANGELOG.md) in the same commit; see "Releases" in [Workflow.md](Workflow.md).
- CelloManager is licensed under AGPL-3.0-only (`LICENSE`). Before adding or updating a package, check that its license is compatible, for example MIT, BSD, Apache-2.0 or AGPL-3.0.
- Follow surrounding C#/Razor conventions; nullable reference types are enabled, and C# generally uses file-scoped namespaces, four-space indentation and braces.
- Keep changes focused; inspect callers and tests before changing startup, service lifetimes, database behavior or UI workflows. Do not overwrite unrelated user changes.
- Before finishing, inspect the diff and run the narrowest meaningful build or tests; report existing configuration blockers separately. Documentation-only changes do not require a build.

## Workflow

[Workflow.md](Workflow.md) describes the whole path of a change from brainstorming to the merged task branch and names the skills for each phase. Read it before starting a change, and read its sections "Final review" and "Commits" before every commit. These limits always apply:

- Small local models never commit. Whoever implements a plan from `plans/`, including the implementing subagent, does not commit, push, merge or move the plan. The planning subagent commits only the acceptance tests with their stubs and the plan.
- Deliver a change without asking: commit, merge the task branch into `develop` without a pull request, push `develop`, and delete the branch. `master` holds the released versions and changes only through pull requests. Pull requests are only for new versions: prepare one only when the user asks for a release, and leave its merge to the user; see phase 8 in [Workflow.md](Workflow.md) and [releases.md](docs/workflow/releases.md). Never raise the version outside a release, enable auto-merge or force a push.
- Subagents are allowed whenever the model considers them appropriate; see "Using skills and subagents" in [Workflow.md](Workflow.md).

## Language
- All code identifiers, commit messages, and comments in English.
- Respond to the user in German.
- Explain plans and progress in German.
- Write all text that users see in German, including validation and error messages.
- Write the root `README.md` and feature specifications in `docs/features/` in German; plans and all other repository documentation are in English.

## Code Conventions
- Use constructor injection (no field injection)
- Keep functions under 40 lines
- Every C# file in a test project, including helpers and fakes, must begin with the comment `// ReSharper disable All` as its first line
