---
sessionId: session-261213-111444-174m
---

# Requirements

### Expected behavior
- Show the main window immediately with an owned `Material.Avalonia.Dialogs` loading dialog; disable all main-window editing and actions until initialization succeeds.
- Close the loading dialog and restore normal controls only after the host has started successfully, including all repository save subscriptions.
- If startup fails, keep editing disabled, report the error, and shut down safely. Closing during loading must not dispose database services while initialization still uses them.
- An early attempt to create a spool is blocked; after loading, a newly created spool persists across restart.

# Technical Design

### Startup and readiness
`Bootstrapper.StartApp()` currently discards `AppServiceHost.Run()`, whose `IHost.RunAsync()` represents the entire host lifetime, not readiness. Split host construction from asynchronous `IHost.StartAsync()`: build synchronously so `Activate<App>()` can resolve dependencies, start once, and retain the startup task as the readiness signal. Start Avalonia on the existing STA thread without awaiting that task first. `StartUpManager.StartAsync()` completes only after `SpoolRepository.Init()` loads all caches and installs its save pipelines, followed by options and task initialization.

### Loading and lifecycle
Initialize the main content grid disabled in `MainWindow.axaml`, before the window can receive input. Once the owner opens, show a non-dismissible owned custom loading dialog from the already-referenced `Material.Avalonia.Dialogs` 3.22.1; keep it outside the disabled grid. Observe the startup task on the UI thread, close the dialog and enable the grid only on success. Handle fast completion, startup exceptions, and owner closure without unobserved tasks or re-enabling a closing window. On failure, log and show an error, then exit. On early close, let the startup task settle before stopping the host, draining `DataOperationManager` and disposing services; do not assume the existing initialization queries support cancellation.

### Test isolation
Provide an internal composition seam for overriding both spool and task SQLite locations before `DataModule.Config()` resolves its default application-data path. Production defaults stay unchanged; tests use temporary databases and a controlled EF query interceptor to pause the initial orders query. Keep `SavePipeline` and migration history unchanged.

### File Structure
- Modify `Reimpl/CelloManager.Avalonia/AppServiceHost.cs`, `Bootstrapper.cs`, and `App.axaml.cs` for host readiness and lifetime coordination.
- Modify `Reimpl/CelloManager.Avalonia/Views/MainWindow.axaml` and `MainWindow.axaml.cs` for the initially disabled content and loading dialog.
- Modify `Reimpl/CelloManager.Avalonia/Core/Data/DataModule.cs` only as needed for isolated test database configuration.
- Add a focused xUnit project under `Reimpl/CelloManager.Startup.Tests/` with compatible Avalonia headless support, startup lifecycle tests, and an isolated persistence regression. Avoid changing the existing test project's unrelated broken reference or stale tests.

### Architecture
```mermaid
graph LR
    B[Bootstrapper] --> H[Host startup task]
    H --> S[StartUpManager]
    S --> R[Repository and save pipelines]
    B --> W[Disabled main window]
    W --> D[Loading dialog]
    H -->|ready| W
    W -->|enabled| E[User edits]
    E --> R
```

# Testing

### Automated validation
- In the focused test project, pause the real initial orders query against disposable SQLite databases. Exercise the main window with headless input and assert the loading dialog is present and an early create attempt cannot mutate or persist a spool.
- Release the query; assert the dialog closes and controls enable. Create a spool through the UI, stop and drain the application, create a fresh host against the same temporary database, and verify the spool exists.
- Check immediate success, startup failure, attempted dialog dismissal, and closing during delayed initialization; verify cleanup and no post-close UI update.
- Build the Windows project and run the focused test project directly. Report any existing solution or legacy test-project reference failures separately; never open or migrate a real user database.

# Delivery Steps

### ✓ Step 1: Expose host startup readiness
The application has a startup task that completes only after hosted-service initialization succeeds.

- Refactor `AppServiceHost` to build the host synchronously and retain its `StartAsync()` task separately from its lifetime.
- Update `Bootstrapper` and `App` to pass readiness without moving Avalonia startup off the STA thread.
- Add an isolated xUnit test project and focused readiness tests using temporary database paths.

### ✓ Step 2: Block editing with a loading dialog
The main window cannot accept edits until its Material loading dialog closes on successful initialization.

- Disable the common toolbar and tab container from the initial XAML state.
- Show a non-dismissible owned custom dialog when the window opens and observe readiness on the UI thread.
- Add headless delayed-orders-query coverage for blocked early edits and persistence of a spool created after readiness and a fresh host restart.

### ✓ Step 3: Handle startup failure and early shutdown
Failed or interrupted startup cannot expose editable controls or dispose services still in use.

- Report startup failures and exit without enabling the main content.
- Coordinate owner closure, host stop, database queue draining, and disposal after the startup task settles.
- Test immediate completion, failure, attempted dialog dismissal, and closing while initialization is delayed; run the focused tests and Windows build.