# Report problems during the JSON import

- **Status:** done
- **Implementer:** small local model (such as Qwen3.5-9B) or stronger.

## Goal

A JSON import either stores every record of the file or returns an error that names the first problem. It no longer reports success after skipping records or storing invalid amounts.

## Cause (confirmed by probe tests against commit 5bd4f23)

`SpoolManager.ImportFromJson` first deserializes `SpoolData[]` and, on a `JsonException`, falls back to a hand-written reader for the old format.

| Input | Current result |
|---|---|
| `NeedAmount: -5` | The strict reader rejects it, the fallback casts the `int` implicitly without validation: success, -5 is stored |
| `NeedAmount: 99999` | Success, 32767 is stored although `/create` rejects it |
| `Amount: -5` | Success, silently changed to 0 |
| All field names in lower case | Unhelpful error "Use of uninitialized Value Object", nothing stored |
| `name`/`category` in lower case, amounts in correct case | Success, nothing stored |
| `NeedAmount` missing | Success, but an uninitialized amount is stored and `ExportToJson` fails afterwards |
| Empty name or category, or an empty list | Success, nothing stored |

`ImportUpdateData` also ignores the `bool` results of `CreateSpool` and `UpdateSpool`.

## Decisions (confirmed by the user)

1. **All or nothing:** one invalid record rejects the whole file before anything is stored. Reason: a repeated import after correcting the file is then unambiguous.
2. **Field names ignore case.** Such files are imported instead of rejected.
3. **All four fields are required** (`Name`, `Category`, `Amount`, `NeedAmount`). The export always writes them. This is stricter than the old-format fallback, which used 0 for missing amounts.
4. **Amounts** are whole numbers from -1 (not set) to 32766, the same range that `/create` accepts.
5. **An empty list is an error**, because nothing was imported.

## Acceptance criteria

| Case | Result | Test in `JsonImportValidationTests` |
|---|---|---|
| Field names in lower, upper or mixed case | `null`, spool stored completely | `FieldNamesIgnoreCase` (3 cases) |
| Second record has an invalid or missing field | Error containing `Datensatz 2: <field> `, nothing stored, not even the valid first record | `InvalidRecordIsReportedAndNothingIsImported` (11 cases) |
| Empty list, root is not a list, entry is not an object | Error named `Import`, nothing stored | `DocumentWithoutRecordsIsReported` (5 cases) |
| `NeedAmount` -1, 0 or 32766 | `null`, value stored | `BoundaryNeedAmountsAreAccepted` (3 cases, regression guard) |
| Export is imported again | `null`, inventory restored | `ExportCanBeImportedAgain` (regression guard) |
| A concurrent change makes the storing of a record fail | Error `Nur x von y Datensätzen wurden importiert` | Diff review; not reproducible deterministically |

## Scope

- **Create:** `NewUI/CelloManager.Core/Logic/Foil/JsonImportReader.cs`
- **Modify:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs`, `NewUI/CelloManager.UI.Hosting/README.md`
- **Delete:** `NewUI/CelloManager.Core/Logic/Foil/ImportResult.cs` (only used by the code that is replaced)
- **Unchanged:** `ISpoolManager`, API endpoints, client proxy, `ErrorMessage`, file resolution, `CreateSpool`, `UpdateSpool`, database schema. Malformed JSON keeps its current error path.
- **Out of scope, report only:**
  - `ImportFromLegacy` has the same weaknesses: it ignores the results and accepts any `Neededamount`.
  - Names that do not start with a digit are still accepted on import, although `/create` rejects them. Rejecting them could make exports of existing inventories impossible to import.
  - Values such as -5 that an earlier import already stored are not repaired. An export that contains them is now rejected with a clear message.

## Assumptions and blockers

- Confirmed: no Razor page calls the import, only the client proxy does. No manual UI checks are needed.
- Confirmed: event ID 2017 is unused.
- No blockers.

## Rules for this task

- Work only with the tests; they use SQLite `:memory:`. Do not start the host or open a real database.
- Do not build `CelloManager.slnx`: `Test\ConsoleApp1` is known to be broken.
- Identifiers and comments in English, user-facing messages in German, methods under 40 lines, file-scoped namespaces, four spaces.
- Small models do not commit. Nobody pushes. Never commit `plans/`.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If the anchor text is missing or occurs more than once, stop and report. Do not guess another location.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch / base branch:** `task/report-import-problems` / `UI_Rewrite`
- **Commit:** `edb3fb43f23886a999422c73f2b43a848ac9a46d`
- **Protected file:** `NewUI/CelloManager.Core.Tests/JsonImportValidationTests.cs`
- **Expected before the implementation:** 19 failures (3 `FieldNamesIgnoreCase`, 11 `InvalidRecordIsReportedAndNothingIsImported`, 5 `DocumentWithoutRecordsIsReported`), 41 passed, 60 in total.
- **Core test command:**

```powershell
dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj
```

## Preflight

```powershell
git branch --show-current
git status --short
```

Expected: `task/report-import-problems`; exactly two `AD` entries (`CelloManager.sln - Kopie.DotSettings` and `NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj`), which stay untouched. Then run the Core test command and expect the 19 failures above.

## Steps

### [x] Step 1: Add a validating reader

- **File:** `NewUI/CelloManager.Core/Logic/Foil/JsonImportReader.cs` (create)
- **Read first:** `NewUI/ColloManager.Services/Data/SpoolAmount.cs`, `NewUI/ColloManager.Services/Data/SpoolData.cs`
- **Change:** `internal static class JsonImportReader` in namespace `CelloManager.Core.Logic.Foil`. Required usings: `System.Diagnostics.CodeAnalysis`, `System.Text.Json`, `ColloManager.Services.Data`, `ColloManager.Services.Logic.Foil.SpoolManager`.
  - The only public method is `TryRead`, with the signature below. It returns `true` with all records in file order, or `false` with an empty array and the error of the first problem.
  - Every error is `new ErrorMessage("Import", $"{problem}. Es wurde nichts importiert.")`.
  - Root is not an array or has no entries: problem `Die Datei enthält keine Liste mit Datensätzen`.
  - Problem in a record: `Datensatz <number>: <record problem>`, counting from 1.
  - Entry is not an object: record problem `Der Eintrag ist kein Objekt`.
  - Check the fields in the order `Name`, `Category`, `Amount`, `NeedAmount`. Ignore unknown fields, including `Id`. If a field occurs twice, the last one counts.
  - `Name` and `Category` must be JSON strings that are not blank, otherwise `<field> fehlt oder ist leer`.
  - `Amount` and `NeedAmount` must be valid amounts, otherwise `<field> fehlt oder ist keine ganze Zahl von -1 bis 32766`.
  - Create each record with `SpoolData.New(name, category, amount, needAmount)`.
  - Split the reading of a record, a text field and an amount field into private `Try...` methods.
- **Critical code:**
  ```csharp
  public static bool TryRead(JsonElement root, out SpoolData[] spools, [NotNullWhen(false)] out ErrorMessage? error)
  ```
  ```csharp
  // Condition for a valid amount; amount is initialized with SpoolAmount.NotSet before.
  value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number)
      && (number == SpoolAmount.NotSet.Value || SpoolAmount.TryFrom(number, out amount))
  ```
  ```csharp
  // Returns an element of kind Undefined if the field is missing.
  private static JsonElement FindField(JsonElement entry, string field)
      => entry.EnumerateObject().LastOrDefault(property => string.Equals(property.Name, field, StringComparison.OrdinalIgnoreCase)).Value;
  ```
- **Do not:** assign an `int` directly to a `SpoolAmount`. The implicit cast does not validate and is the cause of this bug.
- **Run:** the Core test command
- **Expected:** compiles; still the same 19 failures, because nothing uses the reader yet.
- **If it fails:** follow the stop rules.

### [x] Step 2: Report records that were not stored

- **File:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (modify)
- **Read first:** `ImportUpdateData`, `CreateSpool`, `UpdateSpool`
- **Location:** replace the whole method `ImportUpdateData`, at the anchor `private async Task ImportUpdateData(SpoolData spool)`
- **Change:**
  - `private Task<bool> ImportUpdateData(SpoolData spool)` keeps its lookup and arguments, but returns the result of `UpdateSpool` or `CreateSpool`.
  - Insert `private async Task<ErrorMessage?> ImportSpools(SpoolData[] spools)` directly before it. It awaits `ImportUpdateData` for each spool in order and counts the `true` results. It then logs at Information level with `new EventId(2012, "JsonImportCompleted")` and the template `JSON inventory import stored {ImportedCount} of {SpoolCount} records`. It returns `null` if all were stored, otherwise `new ErrorMessage("Import", $"Nur {imported} von {spools.Length} Datensätzen wurden importiert")`.
- **Do not:** run the imports in parallel; for duplicate records the last one must win.
- **Run:** the Core test command
- **Expected:** compiles; still the same 19 failures.
- **If it fails:** follow the stop rules.

### [x] Step 3: Use the reader in the JSON import

- **File:** `NewUI/CelloManager.Core/Logic/Foil/SpoolManager.cs` (modify)
- **Read first:** `ImportFromJson`, `TryImportOldFormat`, `ReadJsonProperty`, `TryImportNewFormat`
- **Location:** in `ImportFromJson`, replace everything after the `if (document is null)` block up to and including the `return null;` at the end of the `try` block. The replaced part contains the anchor `ImportResult result = await TryImportNewFormat(document).ConfigureAwait(false);`
- **Change:**
  - Call `JsonImportReader.TryRead(document.RootElement, out SpoolData[] spools, out ErrorMessage? error)`. If it returns `false`, log a warning with `new EventId(2017, "JsonImportRejected")` and the text `JSON inventory import rejected because the content is invalid`, then return `error`.
  - Otherwise return the awaited result of `ImportSpools(spools)`.
  - Keep the null check, the `catch` and the `finally` block unchanged.
  - Delete the methods `TryImportOldFormat`, `ReadJsonProperty` and `TryImportNewFormat` completely.
- **Do not:** return the task of `ImportSpools` without `await`; the `catch` block would then miss its exceptions. Do not remove `using System.Text.Json;`, the export needs it.
- **Run:** the Core test command
- **Expected:** all 60 tests pass.
- **If it fails:** follow the stop rules.

### [x] Step 4: Remove the unused result type

- **File:** `NewUI/CelloManager.Core/Logic/Foil/ImportResult.cs` (delete)
- **Change:** First run `git grep -nw ImportResult -- "*.cs"`. It must list only this file. Then delete the file.
- **Run:** the Core test command
- **Expected:** all 60 tests pass.
- **If it fails:** follow the stop rules.

### [x] Step 5: Document the rules

- **File:** `NewUI/CelloManager.UI.Hosting/README.md` (modify)
- **Location:** insert a new list item after the line that starts with the anchor `- Missing and forbidden files return the same error`
- **Change:** State in one English list item that a JSON import must be a non-empty list whose records all contain `Name`, `Category`, `Amount` and `NeedAmount`, that field names ignore case, that amounts range from -1 (not set) to 32766, and that one invalid record rejects the whole import.
- **Run:** `git diff --stat`
- **Expected:** the README is listed with one added line.
- **If it fails:** follow the stop rules.

## Final check and handover

Run the Core test command, then the Hosting tests:

```powershell
dotnet test .\NewUI\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj
```

Expected: Core 60/60, Hosting 33/33.

Small models leave the changes uncommitted, report the changed files and check results, and stop. The reviewer follows "Final review" in `AGENTS.md`.

## Completion checklist

- [x] Field names ignore case: `FieldNamesIgnoreCase`
- [x] Invalid records are reported and nothing is stored: `InvalidRecordIsReportedAndNothingIsImported`
- [x] Documents without records are reported: `DocumentWithoutRecordsIsReported`
- [x] Valid boundary values and exports still work: `BoundaryNeedAmountsAreAccepted`, `ExportCanBeImportedAgain`
- [x] Records that could not be stored are reported: diff review of `ImportSpools`
- [x] Existing Core and Hosting tests pass
