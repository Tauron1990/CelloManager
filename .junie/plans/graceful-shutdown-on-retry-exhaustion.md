---
sessionId: session-261213-162806-1c90
---

# Requirements

### Outcome
When either `DurableSubscribe` overload exhausts its existing retry policy, report the failure and gracefully shut down the entire application after the user acknowledges a fatal-error dialog. Reuse the startup-failure presentation path with context-appropriate German text.

Ordinary errors and successful retries must not trigger shutdown. Preserve ordinary error reporting, value delivery, disposal, and the observer overload’s terminal `OnError`. Exceptions thrown by consumer callbacks or the dispatcher itself remain outside the fix.

If the fatal dialog cannot be displayed or its owner closes, log the failure and proceed with shutdown rather than leaving the process running.

# Technical Design

### Design
- `Extensions.DurableSubscribe` keeps `OnErrorRetry(..., 5)` and its existing logging and error dispatch. Handle the final Rx `OnError` explicitly: request fatal shutdown for both overloads, consume it for action-based subscriptions, and forward it to `IObserver<T>.OnError` for observer subscriptions. Avoid duplicate ordinary error dispatch; verify the operator’s terminal-callback behavior.
- Extend the singleton `ErrorDispatcher` with a thread-safe, first-wins, retained terminal signal, separate from `Errors`. A suitable contract is `Task<Exception> FatalError { get; }` and `bool TryReportFatal(Exception error)`, backed by a `TaskCompletionSource<Exception>` with asynchronous continuations. A failure during host or view-model initialization must remain available when `App` attaches later.
- In `App`, observe that signal without blocking source threads and marshal presentation to `Dispatcher.UIThread`. Register before the window opens; defer presentation until the owner is shown, and handle owner closure, dispatcher teardown, and dialog creation/display failures with a logged shutdown fallback. Observe asynchronous failures and release event handlers when no longer needed.
- Generalize `ShowStartupFailureAsync` and `StartUpError` for startup and runtime messages. Route both through one UI-thread, first-wins fatal presentation/shutdown operation so racing startup and runtime failures produce at most one fatal dialog and one shutdown request. Await acknowledgment before calling `desktop.Shutdown()`, then retain `Bootstrapper.StartApp`’s existing startup wait, data drain, and host disposal sequence.
- Coordinate `MainWindowViewModel`’s ordinary error dialogs: serialize their presentation, stop queued dialogs when a fatal signal is retained, and allow any already visible dialog to finish before presenting the fatal dialog. Continue publishing ordinary errors and updating error properties. Keep this coordination UI-specific and do not modify the external message-box library.

### Files
- Modify `Reimpl/CelloManager.Avalonia/Extensions.cs`, `Core/Data/ErrorDispatcher.cs`, `App.axaml.cs`, `ViewModels/MainWindowViewModel.cs`, and `Views/Controls/StartUpError.axaml` and `.axaml.cs`.
- Add focused retry and fatal-lifecycle tests under `Reimpl/CelloManager.Startup.Tests`; use its existing project reference and Avalonia headless test conventions.

```mermaid
graph LR
    Source --> Retry[DurableSubscribe]
    Retry -->|each failure| Errors[ErrorDispatcher.Errors]
    Retry -->|exhausted| Fatal[Retained fatal signal]
    Fatal --> App[App fatal dialog]
    Startup[Startup failure] --> App
    App -->|acknowledged or fallback| Shutdown[Desktop shutdown]
    Shutdown --> Cleanup[Bootstrapper drain and dispose]
```

### Constraints
`CelloManager.Startup.Tests` already refers to startup/window APIs that do not match current production code, including private `Bootstrapper.StopAfterStartupAsync`; the separate `CelloManager.Avalonia.Tests` project has a known missing data-project reference and outdated `ErrorDispatcher` construction. Report pre-existing build failures separately; do not silently repair unrelated project configuration or use real user databases.

# Testing

### Regression coverage
- For both action forms and the observer form, use a counted deferred `Observable.Throw<int>`; assert the configured retries exhaust, the original error is dispatched, the fatal signal is retained, and action subscriptions return without an escaping Rx exception. Verify the observer receives terminal `OnError` once.
- Verify normal values and transient recovery, disposal, no fatal signal for ordinary errors, no extra terminal ordinary dispatch, and first-wins behavior for concurrent fatal requests. Subscribe late to verify the retained signal.
- Use headless or injected UI/lifetime seams to check startup versus runtime text, UI-thread routing, pre-window failures, acknowledgment before shutdown, concurrent startup/runtime failures, queued ordinary dialogs, and unavailable or closed owners. Verify existing drain-then-dispose behavior remains in use.
- Use bounded asynchronous waits rather than sleeps. Run focused tests and the Windows project build where feasible; report existing test-project blockers separately.

# Delivery Steps

### ✓ Step 1: Publish a retained fatal signal on retry exhaustion
Both durable subscription forms request shutdown only when their retry policy reaches terminal failure.

- Extend `ErrorDispatcher` with a thread-safe first-wins retained fatal signal.
- Update both `Extensions.DurableSubscribe` overloads to handle terminal errors explicitly while preserving retry logging, ordinary dispatch, values, and observer notification.
- Add focused tests for exhaustion, retry recovery, disposal, late observation, and concurrent fatal requests.

### ✓ Step 2: Reuse the fatal dialog for startup and runtime failures
A fatal startup or runtime failure follows one acknowledged UI-thread shutdown path.

- Generalize `App.ShowStartupFailureAsync` and the `StartUpError` control with context-specific text.
- Observe retained fatal signals early, wait for a usable owner, and ensure racing failures share one presentation and shutdown operation.
- Handle dialog and owner failures with logged shutdown fallback; preserve `Bootstrapper` cleanup.
- Add headless or seam-based coverage for both contexts, early and concurrent failures, acknowledgment, and fallback.

### ✓ Step 3: Coordinate ordinary dialogs with fatal shutdown
Recoverable error dialogs cannot accumulate ahead of a fatal shutdown prompt.

- Serialize `MainWindowViewModel` error dialogs and suppress queued dialogs after a fatal signal while preserving the error stream and visible error properties.
- Let an already displayed ordinary dialog finish before opening the fatal prompt; clean up subscriptions and event handlers.
- Cover dialog ordering and run focused tests and the relevant build where feasible, reporting pre-existing blockers separately.