---
sessionId: session-261213-162806-1c90
---

# Requirements

### Outcome
When any `DurableSubscribe` exhausts its configured retries, log and dispatch the error, show one fatal notice, and gracefully exit the entire application after acknowledgment. Reuse the startup-failure error path for both startup and fatal runtime failures, with appropriate wording for each. If the UI is genuinely unavailable or the notice cannot be shown, exit without waiting for it.

Preserve retry behavior, ordinary error reporting, normal value delivery, disposal, and the observer overload's terminal `OnError`. Transient failures and other uses of `ErrorDispatcher.Send` must not request shutdown. Exceptions thrown by caller callbacks or the dispatcher remain outside this fix.

# Technical Design

### Terminal signal
`Reimpl/CelloManager.Avalonia/Extensions.cs` keeps the existing `OnErrorRetry` callback and limit of 5; that callback logs and sends each failure. Attach shutdown signaling to the resulting observable's terminal `OnError`, not to the per-attempt callback. Explicitly consume terminal errors in the action overload, and still forward the original terminal error to the supplied observer in the observer overload. Do not send the terminal exception a second time.

Extend the singleton `Core/Data/ErrorDispatcher.cs` with a thread-safe, first-error-wins retained signal, for example `Task<Exception> ShutdownRequested` and `void RequestShutdown(Exception error)`, backed by `TaskCompletionSource<Exception>` with asynchronous continuations. The signal must survive a request before application initialization, never execute UI work inline, and distinguish exhaustion from ordinary `Errors` notifications. Request it before forwarding an observer's `OnError`.

### Shared fatal-error path and application shutdown
Generalize `App.ShowStartupFailureAsync` into one shared asynchronous fatal-error handler invoked by `StartUpTask.StartupFailureHandler` and by the retained exhausted-retry signal. Keep the existing Material dialog, exception message and stack-trace details, and acknowledgment-before-`desktop.Shutdown()` behavior. Pass an explicit startup or runtime context so the title, explanation, and logging describe the cause accurately; do not log or dispatch the runtime exception a second time. Rename `Views/Controls/StartUpError.axaml` and its code-behind to a generic `FatalErrorDetails` control, updating its `x:Class`, constructor, and hard-coded startup text to accept context-specific wording.

`App.axaml.cs` observes the retained signal and marshals handling to `Dispatcher.UIThread`. Coordinate startup and retry failures in the shared handler so the first fatal event owns one dialog and one shutdown, including when both occur concurrently. If initialization is still in progress, retain a retry request until the main window can own a dialog; if the window or UI has closed, dialog creation fails, or the lifetime is already ending, use the appropriate available shutdown path without waiting for acknowledgment. Observe asynchronous failures, avoid unhandled fire-and-forget exceptions, and detach or cancel the listener during shutdown; never invoke Avalonia lifetime APIs from a worker thread.

`ViewModels/MainWindowViewModel.cs` currently opens an independent modal dialog for every ordinary error, including retry failures. Coordinate those dialogs with the shared fatal path: suppress queued ordinary dialogs once a fatal event is latched, close any active ordinary error dialog using a controllable dialog handle, and prevent new work or editing while the fatal notice is pending. Coordinate with `Views/Controls/LoadingDialog.axaml.cs` so its startup loading dialog cannot hide or duplicate the fatal notice, without waiting indefinitely for startup to finish before showing it; do not re-enable editing when startup fails or a fatal event is pending. Keep ordinary recoverable errors nonfatal. Do not modify the external MessageBox project merely to gain control over dialogs; use the existing Material dialog pattern if a controllable local dialog is needed.

Exit through the existing desktop lifetime rather than terminating the process. Once its loop exits, `Bootstrapper.StartApp` waits for startup, drains `DataOperationManager.Shutdown()`, and disposes `AppServiceHost`; retain that ordering and its existing startup-wait behavior.

```mermaid
graph LR
    Source --> Retry[OnErrorRetry]
    Retry -->|each failure| Errors[ErrorDispatcher errors]
    Retry -->|terminal error| Signal[Retained shutdown signal]
    Signal --> App[Shared fatal handler on UI thread]
    Startup[Startup failure] --> App
    App --> Notice[Context-specific fatal notice]
    Notice -->|acknowledge or unavailable| Lifetime[Desktop shutdown]
    Lifetime --> Cleanup[Bootstrapper drain and dispose]
```

### Files
- Modify `Reimpl/CelloManager.Avalonia/Extensions.cs`, `Core/Data/ErrorDispatcher.cs`, `App.axaml.cs`, `ViewModels/MainWindowViewModel.cs`, and `Views/Controls/LoadingDialog.axaml.cs` as needed for the flows above.
- Rename `Reimpl/CelloManager.Avalonia/Views/Controls/StartUpError.axaml` and `StartUpError.axaml.cs` to `FatalErrorDetails.axaml` and `FatalErrorDetails.axaml.cs`, respectively.
- Add focused regression and lifecycle tests under `Reimpl/CelloManager.Startup.Tests`, using its existing headless Avalonia and xUnit patterns and testable UI/lifetime seams.

### Verification constraints
`Reimpl/CelloManager.Avalonia.Tests` has a missing root-level data-project reference and an outdated `ErrorDispatcher` construction. `CelloManager.Startup.Tests/MainWindowStartupTests.cs` currently calls the private `Bootstrapper.StopAfterStartupAsync`, which may independently block that project's compilation. Report confirmed pre-existing blockers separately; do not silently rewrite unrelated project references or tests. Do not use real user databases.

# Testing

### Regression coverage
- For both action forms and the observer overload, use `Observable.Defer` around `Observable.Throw<int>(expected)` to count attempts. Verify the existing retry limit, each dispatched failure, exactly one retained terminal shutdown request, and no duplicate terminal dispatch. For action forms assert subscription does not throw; for the observer assert the same exception reaches `OnError`.
- Verify successful and transiently failing sources preserve value delivery and do not request shutdown; ordinary `Send` calls alone do not request it. Exercise simultaneous exhaustion and a request raised before the UI listener is attached.
- Test on a headless UI or injected dialog/lifetime seams that startup failures and exhausted retries use the shared path with their respective text and original exception details; simultaneous startup and runtime failures produce only one notice and shutdown.
- Verify the notice appears on the UI thread, no shutdown occurs before acknowledgment, queued or active ordinary dialogs do not obstruct it, and unavailable or failing UI takes the fallback path. Cover early startup, already-closing windows, and no re-enabling editing after a fatal event.
- Assert that the shutdown request routes through the desktop lifetime and that the existing startup-wait, data-drain, host-disposal order remains intact. Use bounded async waits rather than sleeps and disposable resources or temporary databases.
- Run focused tests directly against the relevant test project and build `Reimpl/CelloManager.Windows/CelloManager.Windows.csproj` when feasible; distinguish existing blockers from regressions.

# Delivery Steps

### Step 1: Signal exhaustion for both subscription overloads
Exhaustion records one retained shutdown request without losing existing reporting or observer notifications.

- Add the thread-safe terminal signal to `ErrorDispatcher` and keep ordinary error dispatch separate.
- Update both `DurableSubscribe` overloads in `Extensions.cs` to signal only terminal exhaustion; explicitly consume action-based terminal errors and preserve observer `OnError`.
- Add focused tests for persistent, transient, successful, early, and concurrent failures, including retry counts and nonduplicated error dispatch.

### Step 2: Generalize the existing startup-failure dialog
Startup and runtime fatal failures share a context-aware fatal dialog and shutdown handler.

- Generalize `App.ShowStartupFailureAsync` and keep `StartUpTask.StartupFailureHandler` connected to it.
- Rename the `StartUpError` control to `FatalErrorDetails` and parameterize its startup-specific wording while preserving exception details.
- Add focused coverage for startup and runtime wording, exception details, acknowledgment, and shutdown behavior.

### Step 3: Route exhausted retries through the shared fatal path
Exhaustion requests one fatal notice and the application follows its normal graceful cleanup path.

- Wire `App.axaml.cs` to the retained signal with UI-thread dispatch, first-fatal-event coordination, lifecycle-safe listener cleanup, and a fallback when a dialog cannot be shown.
- Coordinate ordinary and startup loading dialogs in `MainWindowViewModel.cs` and `LoadingDialog.axaml.cs` so the fatal notice takes priority and editing remains disabled.
- Add headless or seam-based lifecycle tests for concurrent startup/runtime failures, acknowledgment, fallback, early requests, dialog ordering, and cleanup ordering; run focused tests and the Windows build where feasible.