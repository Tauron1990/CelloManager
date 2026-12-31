# Start the user interface on the server (InteractiveAuto)

- **Status:** `done`
- **Implementer:** the planning session itself (Opus). Service lifetimes, threading and security decided the design, and only a working trial could settle them. The trial became the implementation, so this plan was written afterwards and the acceptance tests were not committed failing. Instead, planted mistakes showed that the tests catch them.
- **Goal:** The first visit is usable much earlier. The user interface runs on the server until the browser has the WebAssembly files, afterwards in the browser.
- **Specification:** `docs/features/server-operation.md` R16 to R18, `docs/features/live-updates.md` R9 and R10

## Decisions

| Question | Decision | Reason |
|---|---|---|
| Prerendering | Off | It would create every view model twice and draw a page without theme and browser functions |
| Data on the server | View models use the back-end managers directly | No detour over HTTP to the same process |
| Threads | `ObserveOnUserInterface()` in every view model; a value sent while subscribing passes at once | Managers send from any thread; the first rendering needs the current state |
| Language | Values are delivered in the execution context of the subscriber | The dispatcher would use the number format of whoever caused the change |
| `ErrorDispatcher` | Scoped for user interfaces, keyed singleton for the back end | Messages of one browser must not appear in another |
| Routing | Own branch at the end of the pipeline | A catch-all page in the main routing would hide the `Map` branches of the API |
| Foreign websites | WebSocket requests with a foreign `Origin` get 403 | They start with `GET`, which the existing check lets through |
| Message size | 16 MB instead of 32 KB | A pasted import is one message |
| Reconnecting | No limit, delays as in the event stream | Works again after hours |
| `index.html` | Stays as offline shell and for the standalone client | The service worker needs a static page |

## Acceptance criteria and checks

1. Every address returns the page in auto mode without prerendering, with the right base: `EveryPage_StartsInAutoModeWithoutPrerendering`.
2. Page and offline shell link the same files, and all are delivered: `OfflineShell_LoadsTheSameFilesAsThePage`, `EveryLinkedFile_IsDelivered`.
3. Foreign websites cannot open a circuit: `WebSocketsOfForeignWebsites_AreRejected`, `Circuits_AreNegotiatedOnlyWithTheOwnOrigin`.
4. No state is shared between browsers: `StateOfAUserInterface_IsNotShared`, `ErrorsOfTheBackEnd_HaveTheirOwnDispatcher`, `EveryViewModel_IsRegisteredPerUserInterface`.
5. Values arrive in order on the dispatcher and in the language of the browser: `UserInterfaceExtensionsTests`.
6. API, 404 and 405 behave as before: the existing host tests. Only `ClientShell_ReplacesMissingCryptoBeforeTheRuntimeStarts` changed, because the page loads another script.

## UI checks

Checked over plain HTTP with a host name other than `localhost`, with Chrome and Edge at the same time, one on the server and one in WebAssembly: all pages, changes in both directions, 3 MB of pasted text, a 5 MB file, export, ordering, German and English number formats, a narrow window, light and dark reconnect dialog, a short interruption, a restart of the server, stopping with an open circuit, and the offline shell on `127.0.0.1`.

Not checked: a second computer.

## Load times

Time until the dashboard is usable, published build, host name other than `localhost`, one run each:

| Connection | Visit | Before | After |
|---|---|---|---|
| unlimited | first | 1337 ms | 648 ms |
| unlimited | second | 1040 ms | 1056 ms |
| unlimited | third | 1033 ms | 1067 ms |
| 20 Mbit/s | first | 3714 ms | 1296 ms |
| 20 Mbit/s | second | 1121 ms | 1667 ms |
| 20 Mbit/s | third | 1142 ms | 1154 ms |

The second visit loads about 1.3 MB that the first one does not fetch in the background.
