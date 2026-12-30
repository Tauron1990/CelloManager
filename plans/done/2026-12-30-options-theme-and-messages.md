# Options: theme manager and message log

- **Status:** implemented and verified. The manual UI checks are open.
- **Recommended implementer:** Opus, because step 4 hooks into server logging, where a mistake causes feedback loops or deadlocks that tests cover only partly.

## Context

The options page (`/options/{Tab?}`) has the tabs `Allgemein` and `Cello Manager`, both placeholders. Four Flare themes are registered in `UITheming.cs`, but nothing in the UI can select them. Errors appear in the browser only as a snackbar for 15 seconds, and server problems only in `Log/log.txt`.

**Goal:** two new tabs at the end. The second to last changes theme, palette and brightness mode. The last collects and shows warnings and errors of this browser and of the server.

Decided by the user:

- Browser **and** server messages are collected. Everyone on the intranet can see the server messages.
- Messages live in memory only: until a page reload (browser) or a server restart (server). No database change.
- Only palettes that belong to the selected theme are offered. A theme change that makes the current palette unsuitable switches to the theme's default palette.

Assumption: the request means two **new** tabs. The existing ones stay unchanged.

## Requirements and acceptance criteria

Approving this plan approves these requirements for the specifications.

**Theme** (`docs/features/theme-selection.md`)

| # | Requirement |
|---|---|
| T1 | Tab order is `Allgemein`, `Cello Manager`, `Theme`, `Meldungen`; the new addresses are `options/theme` and `options/messages` |
| T2 | All registered themes can be selected; a change applies at once, without a save button |
| T3 | Only the palettes of the current theme are offered, each with a color swatch |
| T4 | A theme change keeps a palette that belongs to the new theme (Material 3 and Expressive share theirs), otherwise the theme's default palette is used |
| T5 | Brightness: `System`, `Hell`, `Dunkel`, `Hoher Kontrast` |
| T6 | The choice is stored per browser and survives a reload (Flare already does this) |
| T7 | The fields follow changes made outside the tab, including the restore at startup; a failure goes to `ErrorDispatcher` |

**Messages** (`docs/features/message-log.md`)

| # | Requirement |
|---|---|
| M1 | Everything sent to the browser's `ErrorDispatcher` is collected from app start, even if the options were never opened |
| M2 | Server log entries of level Warning and above appear in every open browser without a reload; earlier ones appear after connecting |
| M3 | One list, newest first: time (local), kind (`Warnung`/`Fehler`), origin (`Browser`/`Server`), area, text; an empty state otherwise |
| M4 | At most 100 entries per origin; the oldest are dropped |
| M5 | A lost connection counts as a warning, in the list and in the snackbar (`Warnung …` instead of `Fehler …`) |
| M6 | Server entries contain message, exception type and exception message, cut to 2000 characters, never a stack trace; that stays in the log file |
| M7 | After a reconnect the server entries are replaced, not duplicated; browser entries stay |

**Out of scope:** storing choices or messages on the server, own palettes, clearing, filtering or exporting messages, reading old log files, client-side `ILogger` output.

## Design

### Theme

Use Flare's `IThemeService`: `Themes`, `CurrentTheme`, `CurrentPalette`, `Mode`, `SetThemeAsync`, `SetPaletteAsync`, `SetModeAsync`, `OnThemeChanged`. Checked in the 0.75.0 source: every `ITheme` has `Palettes` and `DefaultPaletteId`, all of them are registered automatically, and `FlareThemeProvider` saves every change to `localStorage`. No storage code of our own.

- `ThemeViewModel`: lists and current values as reactive properties, refreshed from `OnThemeChanged` (unsubscribe through `CompositeDisposable`); methods `SelectTheme`, `SelectPalette`, `SelectMode` that catch errors and call `ErrorDispatcher.Send`.
- `ThemePanel.razor`: `FlareSelect` for the theme, `FlareSelect` with `ItemTemplate` for the palette, `FlareToggleGroup TValue="ThemeMode?" Mandatory` with `AriaLabel` for the mode. The swatch is the only place with a raw color: it shows the palette's own `Primary`.
- Fix on the way: `wwwroot/index.html` says `data-default-palette="md3-teal"`, but the default in `UITheming.cs` is `Md3Palettes.Blue`. Change it to `md3-blue`; otherwise a first visit starts in the wrong color.

### Messages

```text
Server  ILogger -> LogCollectorProvider -> ServerLogManager (cache, max. 100)
          -> EventsApiHelper == SSE /api/Events ==> EventApi -> ServerLogManagerApi --+
Browser ErrorDispatcher -> ClientMessageLog (singleton, max. 100) -------------------+-> MessagesViewModel
```

- **Contract** (`ColloManager.Services/Logic/Logging/`): `enum LogSeverity { Error, Warning }`, `sealed record LogEntry(EntityId Id, DateTimeOffset Time, LogSeverity Severity, string Source, string Message) : IHasId`, and `IServerLogManager` with `IObservable<IChangeSet<LogEntry, EntityId>> Entries`. State only, so no endpoint and no REST interface.
- **`ErrorMessage`** gets a third parameter `LogSeverity Severity = LogSeverity.Error`; `FormatForUI` uses it. `Error` is the zero value, so JSON without the property stays valid.
- **`ServerLogManager`** (Core, singleton) has `Add(LogEntry)`. Add and trim happen in one `SourceCache.Edit`. `Entries` is `Connect().Batch(250 ms)`: this sends bursts together and keeps subscribers off the logging thread.
- **`LogCollectorProvider`** (Host) is an `ILoggerProvider` registered after `ClearProviders` in `Logging.cs`; Serilog stays as it is.
- **`ClientMessageLog`** (UI) must be created at app start, so `MainLayout` injects it before anything can report an error.
- **`MessagesPanel.razor`** uses `FlareDataGrid` without paging, sorting or filters, because Flare's built-in texts are English. Formatting and sorting belong in the view model.

Critical points:

- `ServerLogManager` and the provider must not inject `ILogger` or `ILoggerFactory`: circular dependency and endless loop.
- `Log` must never throw into the calling code.
- `EventApi.ClearCollections` must clear the new cache (M7).
- No `ObserveOn(Scheduler.Default)` in client code: it starts a thread, which the browser does not support.

## Rules for this task

- Never open the databases in `%APPDATA%\Tauron\CelloManager`; host tests only through `IsolatedHostFactory`; do not start the host against real data.
- Do not build `CelloManager.slnx` (`Test\ConsoleApp1` is broken).
- Code, comments and commits in English; UI texts and specifications in German. New test files start with `// ReSharper disable All`. Functions under 40 lines, constructor injection, MVVM.
- Everything must work over plain HTTP. Look up Flare parameters, because unknown ones are ignored silently.
- Leave the two existing `AD` entries in the Git index alone; commit with explicit paths; do not push.

## Steps

All paths are relative to `NewUI/` unless they start with `docs/` or `plans/`. `Client` and `Host` are the two projects below `CelloManager.UI.Hosting/`.

1. **[x] Specifications.** Create both files from `docs/features/_template.md` with the requirements above and `Status: approved`; commit. Create the branch `task/options-theme-and-messages` from `master`.
2. **[x] Acceptance tests and stubs.** Add the tests below plus stubs that throw `NotImplementedException`. Register a `FakeServerLogManager` in `EditorTestContext`, and add the new stream to `FakeConnection` in `EventReconnectTests`. Check that each test fails for the expected reason; commit. Copy this plan with the commit hash to `plans/open/2026-12-30-options-theme-and-messages.md`, set it to `ready` and commit.
3. **[x] Contract.** The types above, `[JsonSerializable(typeof(Change<LogEntry, EntityId>[]))]` in `SerializerContext.cs`, `SsEventNames.ServerLog`, `ErrorMessage.Severity`.
4. **[x] Server.** `CelloManager.Core/Logic/Logging/ServerLogManager.cs`, registration in `LogicModule.cs`, `Host/LogCollectorProvider.cs`, `Host/Logging.cs`, stream in `Host/Services/EventsApiHelper.cs`.
5. **[x] Client transport.** `IEventApiConnection`, `IEventApi`, `EventApi` (`ReadChanges`, new cache, `ClearCollections`), `ServerLogManagerApi`, registration in `ClientCoreConfig`. The connection loss is sent with `LogSeverity.Warning`.
6. **[x] Messages UI.** `ClientMessageLog`, `MessageModel`, `MessagesViewModel`, `Components/MessagesPanel.razor`, registrations in `CelloManagerUI.cs`; `Layout/MainLayout` injects the log and picks the snackbar severity.
7. **[x] Theme UI.** `ThemeViewModel`, `Components/ThemePanel.razor`, registration, `index.html` fix.
8. **[x] Tabs.** `OptionsViewModel` (`ThemeTab = "theme"`, `MessagesTab = "messages"`) and `Pages/Options.razor`.
9. **[x] Finish.** Update `docs/service-specification.md`: server warnings now do reach the browser, and a state-only service needs no endpoint. Then work through "Final review" in `AGENTS.md`: integrity level, unchanged acceptance tests, complete diff, all tests, specifications to `implemented`, plan to `plans/done/`, commit, merge into `master`.

## Acceptance tests

| File (new) | Covers |
|---|---|
| `CelloManager.UI.Tests/OptionsTabsTests.cs` | T1: order and both addresses |
| `CelloManager.UI.Tests/ThemeManagerTests.cs` | T2–T5, T7: shared palette kept, foreign palette replaced, outside change shown, failure reported |
| `CelloManager.UI.Tests/MessagesTests.cs` | M1, M3, M4, M5: collected before the page opens, merged and sorted, empty state, limit, warning snackbar |
| `CelloManager.Core.Tests/ServerLogManagerTests.cs` | M2, M4: late subscriber gets the current state, limit, parallel `Add` calls |
| `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/ServerLogStreamTests.cs` | M2, M6, M7: a logged warning arrives through `/api/Events`, information does not, no stack trace, text is cut, no duplicates after a reconnect |
| `ColloManager.Services.Tests/LogEntrySerializationTests.cs` | Round trip of server and client options; `ErrorMessage` without severity reads as error |

- **Task branch:** `task/options-theme-and-messages`; **base branch:** `master`
- **Commit:** `dcf7e3f636d94229403674b2c210f493df5f662b`
- **Protected files:** the files above, `CelloManager.UI.Tests/FakeServerLogManager.cs`, `CelloManager.UI.Tests/EditorTestContext.cs` and `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/EventReconnectTests.cs` (also covers M5 and M7)
- **Baseline before the tests:** 26 (Services), 78 (Core), 115 (UI) and 157 (Hosting) passed.
- **Before the implementation:** 1, 4, 19 and 9 tests fail because of the stubs and the missing tabs, stream and registration. Two of them are existing reconnect tests that count the new stream. Regression guards: the `ErrorMessage` serialization tests and `SnackbarNamesTheSeverity` for errors.

T6 is Flare behavior and is checked manually.

## Verification

```powershell
dotnet test --project .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test --project .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test --project .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test --project .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj
```

Record the baseline before step 2. Expected at the end: everything passes, and the build shows no `RZ10012`.

Manual checks for the user, preferably from another machine over plain HTTP:

1. Try every theme, palette and mode, then reload: the choice stays, without a flash of other colors.
2. Clear `flare-*` in `localStorage` and reload: the app starts in blue.
3. Stop and restart the server: a warning appears as a snackbar and in `Meldungen`, and the list recovers without duplicates.
4. Import an invalid file, if an import is reachable: the server warning appears in a second browser as well.
5. Narrow window and keyboard: both tabs stay usable.
