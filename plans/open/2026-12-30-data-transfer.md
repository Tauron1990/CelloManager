# Import and export tab in the foil editor

- **Status:** ready
- **Recommended implementer:** Opus, because the server browses directories for clients and an import overwrites production data.
- **Specification:** `docs/features/data-transfer.md` (new, in German, R1–R12 below). Approving this plan also approves the specification.

## Context

The server can already export foils as JSON and import JSON or old `.db` files, but no page uses it, and prices are not included. The foil editor (`/editor`) gets a third tab, **Import / Export**: download all data as a JSON file, and import from pasted text, a local file (picker or drag and drop), or a file on the server chosen in a small explorer.

Decided by the user: prices are included; the server list offers `.json` and `.db`; every import needs a confirmation.

## Requirements and acceptance criteria

- **R1:** `/editor` has the tabs `Folien`, `Preise`, `Import / Export`. Switching tabs keeps unsaved input.
- **R2:** `Exportieren` downloads all foils and prices as `CelloManager-yyyy-MM-dd.json` (browser's local date).
- **R3:** New format: `{"Spools":[…],"Prices":[{"Name","Price","Lenght"}]}`. An export can be imported again without changes.
- **R4:** The old format (a plain list of foils) still imports. Field names ignore case.
- **R5:** All foils and prices are validated before anything is stored. One invalid record rejects the whole import and names its section and number.
- **R6:** An import updates existing entries, adds missing ones and deletes nothing.
- **R7:** Source `Text`: paste JSON. Only text starting with `[` or `{` can be submitted, so it is never treated as a server path.
- **R8:** Source `Datei`: one `.json` file up to 10 MB, by picker or drag and drop.
- **R9:** Source `Server`: an explorer over the permitted import directories, with folders first, then `.json` and `.db` files with date and size. Actions: open folder, up, refresh, select file.
- **R10:** The explorer never shows or opens anything outside the permitted directories, and no links or junctions. Missing and forbidden folders give the same answer.
- **R11:** Every import opens a dialog that names the source and says that existing amounts and prices are overwritten and that this cannot be undone. Cancel changes nothing.
- **R12:** Success and rejection appear in the tab; unexpected errors appear as a snackbar. Buttons are disabled while an operation runs. After an import, the price editor shows the new price.

**Out of scope:** exporting orders, writing files on the server, deleting missing entries, undo, uploading `.db` files from the browser, creating the import directory.

## Design decisions

- **Atomicity:** validation covers the whole file, but storing still runs record by record, as today. If storing fails midway, earlier records stay imported.
- **Paths:** the explorer sends full server paths to the browser. The existing import already accepts them, and they show the user where to put files.
- **Older versions** of the application cannot import the new format. State this in the README.
- **Download:** Flare's `IFlareDownload` (Blob and anchor, already registered by `AddFlare`) works over plain HTTP. No own JavaScript is needed.

## Contracts

New in `ColloManager.Services/Logic/Foil/ImportFiles/`:

```csharp
public interface IImportFileManager
{
    /// <summary>Lists a folder, or the permitted directories if the path is null. Unit if missing or not permitted.</summary>
    Task<Maybe<ImportFolderContent>> GetContent(string? path);
}
public sealed record ImportFolderContent(string? Path, string? ParentPath, ImportFileEntry[] Entries);
public sealed record ImportFileEntry(string Path, string Name, ImportEntryKind Kind, long Size, DateTimeOffset? Modified);
public enum ImportEntryKind { Folder, Json, LegacyDatabase }
```

- `Path == null` is the overview of all permitted directories, including ones that do not exist. `ParentPath` is null for a permitted directory itself; "up" then leads to the overview.
- New record `InventoryData(SpoolData[] Spools, PriceDefinition[] Prices)` next to `ISpoolManager`. The signatures of `ISpoolManager` do not change.
- Register `InventoryData` and `ImportFolderContent` in `SerializerContext`.
- Endpoint: `GET /api/import-file-manager/content?path=` returns `ImportFolderContent?`, status 200 with `null` if unavailable (as in `SpoolPriceManagerApi.Find`).

## Steps

Paths are relative to `NewUI/` unless they start with `docs/` or `plans/`. `Client` and `Host` are the projects below `CelloManager.UI.Hosting/`. Affected projects compile after every step.

1. **[x] Specification and branch.** Create `docs/features/data-transfer.md` from `_template.md` with `Status: approved` and commit it. Record the test baseline. Create `task/data-transfer` from `master`.
2. **[x] Acceptance tests and stubs.** Write the tests below plus stubs that throw `NotImplementedException`. Check that each fails for the expected reason and commit. Copy this plan to `plans/open/2026-12-30-data-transfer.md` with the commit hash, set it to `ready` and commit.
3. **[ ] Export and import with prices.**
   - `CelloManager.Core/Data/SpoolRepository.cs`: add `PriceItems`, like `SpoolItems`.
   - `CelloManager.Core/Logic/Foil/JsonImportReader.cs`: accept a list, or an object with `Spools` and/or `Prices`; return both. An object with neither field or without any records is rejected. Existing messages for foils stay `Datensatz N: …`; prices use `Preis N: …`. Check ranges explicitly as `TryReadAmount` does; `-1` means `NotSet`, so that every export can be read back.
   - `CelloManager.Core/Logic/Foil/SpoolManager.cs`: export `InventoryData`; import prices through `SpoolRepository.UpdatePrice` and include them in the counts. Report a `JsonException` in German as invalid JSON instead of the raw exception text.
4. **[ ] Directory listing on the server.**
   - `CelloManager.Core/Logic/Foil/ImportFileResolver.cs`: add `ListFolder(string? path)`, reusing `IsBelow` and `ContainsLink`. A permitted directory itself is allowed.
   - **Critical order:** lexical check, then link check, then file system access. Otherwise a UNC path would already contact a foreign host.
   - List with `EnumerationOptions { IgnoreInaccessible = true }`, skip entries whose `LinkTarget` is not null, and treat I/O and access errors as unavailable.
   - New `ImportFileManager` in the same folder, registered as a singleton in `LogicModule`. It logs rejected folders with event 5000 and never returns the reason.
5. **[ ] Endpoint and client proxy.** `Host/Services/ImportFileManagerApi.cs`, called in `Host/Program.cs`; `Client/Core/IImportFileManagerApi.cs` and `ImportFileManagerApi.cs`; both registrations in `ClientCoreConfig` with `api/import-file-manager` (no leading slash).
6. **[ ] View models** in `CelloManager.UI/ViewModels`, registered in `CelloManagerUI.Register`:
   - `ImportFileBrowserViewModel`: load, open, up, refresh, select; sorting and formatting of date and size. If there is only one permitted directory, open it at once. If a folder is unavailable, show its path and a hint. Drop answers for a folder that is no longer current.
   - `DataTransferViewModel`: export; one request command per source, which sets the pending import and opens the dialog; confirm and cancel; message and error. `.json` goes to `ImportFromJson`, `.db` to `ImportFromLegacy`.
   - **Critical:** read local files with `OpenReadStream(10 * 1024 * 1024)`, because the default limit is 500 KB. Use a `StreamReader`, which removes a byte order mark.
   - New singleton `InventoryImportSignal` in `CelloManager.UI`: raised after every import attempt that reached the server; `PriceEditorViewModel` then reloads the selected category. This discards an unsaved price, which would otherwise overwrite the imported one.
7. **[ ] Views.**
   - `Components/DataTransferPanel.razor`: export area, then nested `FlareTabs` `Text` (`FlareTextArea`, `Immediate`), `Datei` (`FlareFileUploadZone`, `Accept=".json"`, `MaxFiles="1"`, German `DropText` and `AriaLabel`) and `Server`; one `Importieren` button per source; dialog as in `FoilEditorPanel.razor`.
   - `Components/ImportFileBrowser.razor`: current path, icon buttons for up and refresh with `AriaLabel`, `FlareList` with `FlareListItem` (folder and file icons, `Selected`), loading and empty states.
   - `Pages/FoilEditor.razor`: add `<FlareTab Key="transfer" Label="Import / Export">`; change the comment from "both areas" to "all areas".
8. **[ ] Documentation.** Update `CelloManager.UI.Hosting/README.md` (format, explorer, compatibility) and the used event ranges in `docs/service-specification.md`.
9. **[ ] Finish.** Work through "Final review" in `AGENTS.md`: integrity level, protected tests, full diff, all tests, specification to `implemented`, plan to `plans/done/`, commit, merge into `master`.

## Acceptance tests

| File | Covers |
|---|---|
| `CelloManager.Core.Tests/InventoryTransferTests.cs` (new) | R3–R6: round trip with prices and unset values, old format, invalid price stores nothing, empty object, invalid JSON |
| `CelloManager.Core.Tests/ImportFolderTests.cs` (new) | R9, R10: overview, subfolders, file types, `..`, similar prefix, UNC path, junction hidden and not opened, missing equals forbidden |
| `ColloManager.Services.Tests/InventoryDataSerializationTests.cs` (new) | Round trip of the new types with server and client options |
| `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/ImportFileApiTests.cs` (new) | Proxy against the endpoint: null path, paths with spaces, umlauts, `&` and `#`, unavailable folder. Also that imported text, including quotes and umlauts, reaches the manager unchanged; existing tests only check that the call arrives |
| `CelloManager.UI.Tests/DataTransferTests.cs` (new) | R1, R2, R7–R9, R11, R12: file name and content, a file over 500 KB, dialog confirm and cancel, errors, disabled state, price reload |

Supporting changes: new `FakeImportFileManager`, registration in `EditorTestContext.cs`, and working export/import in `FakeSpoolManager.cs`. `FoilEditorTests.ShowsFoilAndPriceAreas` expects exactly two tabs and must be adapted to the third tab and the nested ones. `PriceEditorTests.CreateEditor` passes the new signal. All other existing tests stay unchanged, especially `JsonImportValidationTests` and `ImportFileTests`.

- **Task branch:** `task/data-transfer`; **base branch:** `master`
- **Commit:** `4277545bf38b28243c107c7ba2b664eec48cf634`
- **Protected files:** the new files above, `CelloManager.UI.Tests/FakeImportFileManager.cs`, `FakeSpoolManager.cs`, `EditorTestContext.cs`, `FoilEditorTests.cs` and `PriceEditorTests.cs` in the same project.
- **Baseline before the tests:** 30 (Services), 82 (Core), 135 of 137 (UI) and 164 (Hosting) passed. The two failing UI tests, `ResponsiveLayoutTests.ClosingTheDrawerInANarrowWindowDoesNotBreakTheLayout` and `ChangingTheWidthDoesNotBreakTheLayout`, come from `FlareLayout` and are unrelated.
- **Before the implementation:** 0, 27, 28 (including those two) and 3 tests fail. The view model stubs do nothing instead of throwing, because an exception from a `ReactiveCommand` ends the whole test process. Regression guards: the serialization tests and `ImportedTextReachesTheManagerUnchanged`.

## Rules for this task

- Never open the databases in `%APPDATA%\Tauron\CelloManager`. Host tests only through `IsolatedHostFactory`; tests use temporary directories. Do not run the host against real data.
- Do not build `CelloManager.slnx` (`Test\ConsoleApp1` is broken).
- Everything must work over plain HTTP. `GET` never changes state.
- Code, comments and commits in English; UI texts and the specification in German. New test files start with `// ReSharper disable All`. Functions under 40 lines, constructor injection, MVVM.
- Look up every Flare parameter that is new to the repository, because unknown ones are ignored silently.
- Leave the two existing `AD` entries in the Git index alone, commit with explicit paths, do not push.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Verification

```powershell
dotnet test --project .\NewUI\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj
dotnet test --project .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
dotnet test --project .\NewUI\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj
dotnet test --project .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
dotnet build .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj
```

Expected: everything passes, and the build shows no `RZ10012`.

Manual checks for the user, from another machine over plain HTTP and with a test database (`--DatabaseDirectory=…`):

1. Export: the JSON file downloads and contains foils and prices.
2. Import that file through each of the three sources, including drag and drop. The foil list updates in a second browser as well.
3. Cancel the dialog: nothing changes. Import a broken file: the message names the record and nothing changes.
4. Explorer: open subfolders, go up, refresh after copying a file, import an old `.db`; repeat with the keyboard and in a narrow window.
