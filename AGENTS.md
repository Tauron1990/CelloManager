# Repository guide for agents

## Repository map

- `Reimpl\CelloManager.Windows` is the Windows executable; `Program.Main` hands off to `Bootstrapper.StartApp`.
- `Reimpl\CelloManager.Avalonia` contains the Avalonia application, UI, view models, and service wiring. `Bootstrapper` initializes the app; `AppServiceHost` configures logging and dependency injection.
- `Reimpl\CelloManager.Data` contains the current data layer. `DataOperationManager` queues database work and applies pending Entity Framework migrations.
- `Reimpl\CelloManager.Avalonia.Tests` contains xUnit tests. It is not included in `CelloManager.sln`.
- `Reimpl\Extern\ThingLing.Avalonia.Controls.MessageBox` is a referenced external control project. `Reimpl\SideApp\ScanHelper` is a separate MAUI app.
- `CelloManager.Data` and `CelloManager.Windows` also appear at the repository root; do not assume they are the same projects as their `Reimpl` counterparts.

## Avalonia UI architecture

- The Avalonia application follows MVVM with ReactiveUI. `ViewModelBase` derives from `ReactiveObject`; keep UI state and application actions in view models, and use views for presentation and UI-specific event handling.
- `MainViewModule` explicitly maps view-model types to views. `ViewTemplateLocator` resolves data templates for `ViewModelBase` instances through that locator, so add a mapping when adding a view/view-model pair. The main window is assigned separately in `App.OnFrameworkInitializationCompleted`.
- Views commonly inherit from `ReactiveUserControl<TViewModel>` or `ReactiveWindow<TViewModel>`. Follow the existing view's binding style: some use XAML bindings, while others bind controls and commands in code-behind within `WhenActivated`, returning the resulting disposables so bindings are released on deactivation.
- Prefer ReactiveUI source generators when declaring observable properties and commands in view models (for example, `[ReactiveCommand]` generates command properties on partial view models). Existing code may use manual patterns such as `RaiseAndSetIfChanged`; use those when a generator is unsuitable.
- Reactive streams and DynamicData collections that update UI-bound state are observed on `RxSchedulers.MainThreadScheduler` before binding or mutating UI-facing collections. Follow nearby pipelines' error handling, including `DurableSubscribe` with `ErrorDispatcher` where used.
- Dispose subscriptions according to their owner: view activation bindings are activation-scoped; view-model streams use `DisposeWith`, generated disposal attributes, or explicit `IDisposable`/`IAsyncDisposable` cleanup. Inspect ownership when adding subscriptions to avoid retaining views or scoped services.
- Services are registered through modules called by `AppServiceHost`; view-model lifetimes vary (for example, `MainWindowViewModel` is singleton while several feature view models are scoped). Inspect the module and factory path before changing registration or resolving scoped dependencies.

## SDK and useful commands

`global.json` requests .NET SDK `11.0.100`, with `latestMajor` roll-forward and prereleases allowed. Work from the repository root in PowerShell; confirm a compatible SDK and the required workloads are installed before building.

```powershell
dotnet --info
dotnet build .\Reimpl\CelloManager.Windows\CelloManager.Windows.csproj
dotnet run --project .\Reimpl\CelloManager.Windows\CelloManager.Windows.csproj
dotnet test .\Reimpl\CelloManager.Avalonia.Tests\CelloManager.Avalonia.Tests.csproj
```

Run focused tests when changing a specific area. The test project targets `net11.0` and uses xUnit; invoke it directly rather than expecting `dotnet test .\CelloManager.sln` to include it.

## Known project-file mismatches

- `CelloManager.sln` refers to `SideApp\ScanHelper\ScanHelper.csproj`, but the checked-in project is at `Reimpl\SideApp\ScanHelper\ScanHelper.csproj`. The MAUI project targets Android and, on Windows, Windows; building it also requires the corresponding MAUI workloads.
- `Reimpl\CelloManager.Avalonia.Tests\CelloManager.Avalonia.Tests.csproj` references `..\..\CelloManager.Data\CelloManager.Data.csproj`, which resolves to a missing root-level project file. The current data project is at `Reimpl\CelloManager.Data\CelloManager.Data.csproj`.
- Treat solution-wide build/test failures involving these paths as existing repository configuration issues; do not silently rewrite project references as part of an unrelated task. Report any such failures separately from failures introduced by a change.

## Change and data-safety guidance

- Follow the surrounding C# conventions: nullable reference types are enabled in the main projects, and existing code generally uses file-scoped namespaces, four-space indentation, and braces. Preserve the style of the file being changed.
- Keep changes focused. Inspect related callers and tests before changing service registration, app startup, database behavior, or UI workflows.
- Database files are stored under the current user's application data directory at `%APPDATA%\Tauron\CelloManager`. Avoid opening, replacing, deleting, or migrating a real user database during development or tests unless the task explicitly requires it and the data is safely backed up.
- Database migrations live in `Reimpl\CelloManager.Data\Migrations` and `Reimpl\CelloManager.Avalonia\Migrations`. Do not edit or remove migrations casually; preserve migration history and verify schema-related changes against a disposable database.
- Do not overwrite or discard unrelated user changes. Before finishing, inspect the diff and run the narrowest meaningful build or test available; mention when a known broken reference prevents verification.
