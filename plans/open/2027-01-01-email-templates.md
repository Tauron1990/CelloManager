# E-mail templates

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because the risky parts (rendering of text that users enter, serialized changes of the shared entry) are in the plan as code that the planner compiled and tested, and everything else follows existing patterns with prescribed texts and acceptance tests.
- **Goal:** On a new page "E-Mails" users create templates with their own fields and turn them, through a short form, into a mail in their mail program. Templates apply to all browsers at once.
- **Specification:** [docs/features/email-templates.md](../../docs/features/email-templates.md), R1 to R20, "Fehler- und Grenzfälle" and "Daten"

## Acceptance criteria

`Rule`, `Json`, `Render`, `Core`, `Api`, `Events`, `Http`, `Page`, `Editor` and `Form` stand for the test classes under "Acceptance tests". `UI n` is a check under "UI checks for phase 7".

| Requirement | Criterion | Check |
| --- | --- | --- |
| Menu | "E-Mails" (`emails`) stands between the group "Cello Manager" and "Optionen" | Page `MenuShowsThePage...` |
| R1 | One card per template with name and recipient or "kein Empfänger", sorted by name. Without templates a hint explains the first one. Nothing is supplied | Page `TemplatesAreShownAsCards...`, `WithoutTemplates...`; Core `ThereAreNoTemplatesAtFirst` |
| R2 | "Löschen" asks and then deletes for good | Page `DeletingAsksFirst`, `FailedDeletionIsReported`; Core `DeletedTemplateIsGone...` |
| R3 | "Verwenden" opens the form with the defaults: general fields first, then positions, in the order of the template | Form `FormStartsWithTheDefaults...` |
| R4 | With position fields the form starts with one position; 1 to 100 are allowed. Without them the section is missing | Form `PositionsCanBeAddedAndRemoved`, `AtMostHundredPositions...`, `WithoutPositionFields...`; Render `UnsuitableInput...`, `HundredPositions...` |
| R5 | "E-Mail erstellen" is enabled only with valid input; the server checks again | Form `InvalidInput...`, `TooLongText...`, `OptionalFieldsMayBeEmpty`; Render `UnsuitableInput...` |
| R6 | The mail opens through `mailto:`. If the link exceeds 2000 characters, the dialog with the text and "E-Mail ohne Text öffnen" appears | Render `TooLongLinkOmitsTheText`; Form `LongMailIsShownForCopying`; UI 5 |
| R7 | The form stays open with its input until it is closed; the input is not stored | Form `MailIsOpenedAsOftenAsWanted...` |
| R8 | The six kinds with their input, limits and German format | Rule `ValuesFollowTheRules...`, `TextValuesHaveAMaximumLength`, `OnlyRequiredFields...`; Render `ValuesAreFormatted...`; Form `EveryKindCanBeEntered`; Editor `YesNoCannotBeRequired`, `DefaultsOfTheOtherKinds...`; UI 3 |
| R9 | An optional field without input is an empty text | Render `MissingOptionalValue...`; Form `OptionalFieldsMayBeEmpty`, `OptionalChoiceCanBeCleared` |
| R10 | The editor suggests the placeholder from the label; syntax, reserved names and uniqueness are checked | Rule `PlaceholderIsSuggested...`, `LongSuggestionIsCut`, `PlaceholdersAreLimited`, `PlaceholderHasAtMost...`; Render `OtherNamesOfScribanAreUsable`; Editor `PlaceholderFollowsTheLabel...`, `InvalidInput...` |
| R11 | Fields can be added, removed and moved; texts are not adapted to a changed placeholder | Editor `FieldsCanBeMovedAndRemoved`, `RenamingAnExistingField...` |
| R12, R13 | Each text has exactly its placeholders; the help names them with an example for each condition | Render `EveryTextHasItsPlaceholders`, `PlaceholderAtTheWrongPlace...`; Editor `HelpNames...` |
| R14 | Input is never executed as a template | Render `InputIsNeverExecuted`, `TemplateCannotExecuteInputEither` |
| R15 | The finished subject has one line; an empty one or more than 200 characters give a message instead of a mail | Render `SubjectHasOneLine`, `EmptyOrLongSubject...` |
| R16 | A new template starts with the example | Rule `NewTemplateStartsWithTheExample...`; Editor `NewTemplateStarts...` |
| R17 | All rules for saving | Rule `ValidTemplate...`, `InvalidTemplate...`, `ChoiceHasDifferentEntries`, `DefaultFollows...`; Core `InvalidTemplateIsRejected...`, `AtMostHundred...`, `ConcurrentTemplatesWithTheSameName...`; Editor `InvalidInput...`, `ChoiceNeeds...`, `NumberOfFields...`, `WithoutPositionFields...`; Page `AtMostHundred...` |
| R18 | Saving tries all texts with and without the optional fields; the message names text, line and column; the old state stays | Render `MistakeIsReported...`, `MistakeIsFoundWithAndWithout...`; Core `RejectedChangeKeeps...`; Api `RejectionReaches...`; Editor `RejectionIsShown...` |
| R19 | "Vorschau" checks like saving, stores nothing and shows subject and text with defaults as samples and two positions | Render `PreviewUses...`, `PreviewFindsASample...`; Core `PreviewStoresNothing`; Api `PreviewReaches...`; Editor `PreviewShows...` |
| R20 | Saving returns to the cards; "Abbrechen" asks only if there are unsaved changes | Editor `NewTemplateStarts...`, `CancelWithoutChanges...`, `CancelAsks...` |
| Case: template changed while its form is open | The form stays. Fitting input uses the new text, otherwise a message asks to open the form again | Form `ChangesOfOtherBrowsersKeepTheForm`, `RejectionIsShownInTheForm...`; Core `MailUsesTheCurrentTemplate`, `ReasonForAMissingMail...` |
| Case: template deleted while its form is open | Message, no mail | Core `ReasonForAMissingMail...`; Api `TemplateIsSavedUsedAndDeleted` |
| Cases: two browsers edit | Unsaved input stays, the last save wins; different templates do not overwrite each other | Editor `ChangesOfOtherBrowsersKeepTheInput`; Core `ConcurrentChanges...` |
| Case: deleted while it is edited | Saving creates it again | Core `DeletedTemplateIsGoneAndCanBeSavedAgain`; Editor `ChangesOfOtherBrowsers...` |
| Case: fails only with real input | Message with the reason, the input stays | Form `RejectionIsShownInTheForm...`, `FailedRequest...` |
| Case: leaving the page | Unsaved input is lost without a question | Page `LeavingThePageDiscardsTheInput` |
| Case: stored templates unreadable | No templates, a message, creating is locked, nothing is overwritten, warning in the server log | Core `UnreadableTemplatesAreKept`; Page `UnreadableTemplates...` |
| Data | Stored in the table `Options`; names, addresses and texts are not logged | Core `SavedTemplatesReach...`, `NamesAddressesAndTexts...`; Json all |
| Live updates | Changes appear in every browser without reloading | Api `ChangesArrive...`; Events `MailTemplates_Reach...`; Page `ChangesOfOtherBrowsersAppear...` |
| Order mail unchanged | Its tests pass unchanged | existing `OrderMailRendererTests`, `OrderMailManagerTests`, `OrderMailTests` |

## Scope

Paths are relative to `Src`. `Host` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting`, `Client` is `CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`.

- **Implement the stubs:** in `ColloManager.Services/Logic/Mails`: `MailRules.cs`, `MailField.cs`, `MailFieldKind.cs`, `MailInput.cs`, `MailTemplate.cs`, `MailTemplateList.cs`; in `CelloManager.Core/Logic/Mails`: `MailTemplateRenderer.cs`, `MailTemplateManager.cs`; `Client/Core/MailTemplateManagerApi.cs`, `Client/Core/EventApi.cs` (property `MailTemplates`); `CelloManager.UI/Pages/Emails.razor` and `Emails.razor.cs`
- **Modify:** `ColloManager.Services/SerializerContext.cs`; `CelloManager.Core/Logic/LogicModule.cs`, `CelloManager.Core/Logic/Foil/OrderMailRenderer.cs`, `CelloManager.Core/Logic/Foil/OrderMailManager.cs`; `Host/Program.cs`, `Host/Services/EventsApiHelper.cs`; `Client/Core/ClientCoreConfig.cs`; in `CelloManager.UI`: `CelloManagerUI.cs`, `_Imports.razor`, `Layout/MainLayout.razor`, `Components/Foil/OrderMailDialog.razor`, `ViewModels/Foil/OrderMailViewModel.cs`; `AGENTS.md`, `CHANGELOG.md`, `docs/service-specification.md`, `docs/features/app-layout.md`, `docs/features/live-updates.md`
- **Create:** in `CelloManager.Core/Logic/Mails`: `TemplateText.cs`, `TemplateTextException.cs`, `MailLink.cs`, `MailSample.cs`; `Host/Services/MailTemplateManagerApi.cs`; in `CelloManager.UI/ViewModels/Mails`: `MailFieldViewModel.cs`, `MailFieldListViewModel.cs`, `MailTemplateEditorViewModel.cs`, `MailInputViewModel.cs`, `MailPositionViewModel.cs`, `MailFormViewModel.cs`, `MailTemplatesViewModel.cs`; in `CelloManager.UI/Components/Mails`: `MailTemplateCards.razor`, `MailTemplateEditor.razor`, `MailFieldList.razor`, `MailFieldRow.razor`, `MailPlaceholderHelp.razor`, `MailForm.razor`, `MailInputField.razor`
- **Already complete in the commit of the tests:** `IMailTemplateManager`, `MailValue`, `MailPosition`, `CreateMailRequest`, `MailPreview`, `MailPreviewResult`, `StoredMailTemplates`, `IMailTemplateManagerApi`, `SsEventNames.MailTemplates`, the properties in `IEventApi` and `IEventApiConnection`.
- **Unchanged:** database, migrations, packages, behavior of the order mail, `OptionsRepository`, `README.md` (it does not describe single pages), `docs/features/email-templates.md` (the reviewer sets its status).
- **Out of scope:** everything under "Abgrenzung" in the specification.

## Decisions, facts and assumptions

- **Facts:** `OptionsRepository.Watch` starts with the current state and `AddOrUpdate` returns after the cache has changed, so `Templates.FirstAsync()` inside the gate delivers every earlier change.
- On the first visit the user interface runs on the server and calls `MailTemplateManager` without the endpoint. The manager therefore checks every template and input itself.
- Values reach Scriban only as strings and are never parsed. The exceptions are the functions `object.eval` and `object.eval_template`, which execute a string; they are removed from each context. The set of built-in functions is not shared between contexts.
- `MailtoBuilder` rejects tabs and other control characters in the subject, and some addresses that `MailAddress` accepts (for example umlauts before the `@`). Only the server finds the latter.
- `ImmutableList` compares references. Records with a list need their own equality; otherwise `DistinctUntilChanged` and the detection of unsaved changes do not work.
- `ReactiveObject` already has a member `Changed`. The streams of the new view models are therefore called `ChangedInput()`.
- **Date input:** a `FlareTextField` with `Type="date"` instead of `FlareDatePicker`. The calendar of the browser is in the language of the user, also over plain HTTP, and its value already has the format of the contract. `FlareDatePicker` has English texts that would need a localization layer. Checked in the browser.
- `FlareNumericField` renders `type="number"`: the browser shows `2,5` but sends `2.5`. Values that are no number arrive as null, as in the existing forms.
- **Assumptions (details not in the specification):** length and emptiness of the finished subject (R15) are checked only for a real mail, not when saving; the placeholder is suggested only for fields added in this editor session, because texts already use the others; changing the kind clears the default; deleting a template that another browser deleted already is no error; all positions together may have at most 100,000 characters and all texts of a mail 2 seconds, like the order mail; "E-Mails" keeps the form open behind the dialog with a long text.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`, `%LOCALAPPDATA%\Tauron\CelloManager`, on Linux `~/.config/Tauron/CelloManager`). The implementer does not need to start the host. Tests use disposable databases.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, no threads, `ConfigureAwait(true)` in view models.
- MVVM: checks and derived values in the view model, commands through `CommandHelper`.
- Flare parameters: use only those that already occur in the repository, in `.claude/skills/flare-blazor/references/api.md` or in this plan. Unknown ones are ignored without an error.
- Identifiers and comments in English, visible texts in German, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled. The first line of every C# file in a test project is `// ReSharper disable All`.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/email-templates`; **base branch:** `develop`
- **Commit:** `28e68b3424c78b935a03cf7a3d1881abeed9bcb5`
- **Protected files:** all files of the four test projects, in particular
  - `Src/ColloManager.Services.Tests/MailTemplateRulesTests.cs` (Rule), `MailTemplateSerializationTests.cs` (Json)
  - `Src/CelloManager.Core.Tests/MailTemplateRendererTests.cs` (Render), `MailTemplateManagerTests.cs` (Core)
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/MailTemplateApiTests.cs` (Api), `EventReconnectTests.cs` (Events), `HttpMethodTests.cs` (Http)
  - `Src/CelloManager.UI.Tests/MailTemplatesPageTests.cs` (Page), `MailTemplateEditorTests.cs` (Editor), `MailFormTests.cs` (Form), `MailTemplateTestContext.cs`, `FakeMailTemplateManager.cs`, `EditorTestContext.cs`
- **Command:** `dotnet test --project <project>`

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests/ColloManager.Services.Tests.csproj` | 79 passed | 205, 126 failed | `NotImplementedException`; equality by reference; kind stored as number; type not registered | 205 passed |
| `Src/CelloManager.Core.Tests/CelloManager.Core.Tests.csproj` | 427, 421 passed, 6 skipped | 516, 89 failed, 6 skipped | `NotImplementedException`, partly inside a `TypeInitializationException` | 525, 519 passed, 6 skipped |
| `Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj` | 310 passed | 374, 64 failed | `NotImplementedException`, partly inside a `TypeInitializationException`; link `emails` not found | 374 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CelloManager.UI.Hosting.Tests.csproj` | 266 passed | 292, 24 failed | 404 instead of the expected status, event missing, proxy not registered, `NotImplementedException` | 292 passed |

- The number of Core tests grows from 516 to 525 as soon as `MailTemplate.CreateExample` works, because it creates the cases of `InvalidTemplateIsRejectedByPreviewAndSave`.
- Two tests that existed before now fail on purpose, because their fake connection also expects the new stream: `Reconnect_SubscribesEveryStreamExactlyOnce` and `FailedAttempts_ContinueWithGrowingDelaysAndAreReportedOnce`.
- Regression guards that already pass: the three new cases of Http `ForeignOrigin_MayNotChangeAnything` and the 404 case of `DeleteOfAMissingTemplate_ReturnsItsStatus`.
- The planner made all tests pass with a trial implementation in a temporary worktree, which has been removed. All snippets below come from it. The 6 skipped tests were skipped before as well.

## Preflight

1. `git branch --show-current` prints `task/email-templates`.
2. `git status --short` prints nothing.
3. `git diff 28e68b3424c78b935a03cf7a3d1881abeed9bcb5 -- Src` prints nothing.
4. The four test commands give the numbers in column "Now".

## Steps

### [ ] Step 1: Complete the contract

- **Files:** the six stubs in `Src/ColloManager.Services/Logic/Mails`, `Src/ColloManager.Services/SerializerContext.cs` (modify)
- **Read first:** `Src/ColloManager.Services/Logic/Foil/Orders/OrderLevelSettings.cs`
- **Change:** keep the signatures, constants and comments of the stubs.
  - `SerializerContext`: register `StoredMailTemplates`, `MailTemplateList`, `MailTemplate`, `CreateMailRequest` and `MailPreview` with `[JsonSerializable]` after `OrderMail`.
  - `MailFieldKind`: `[JsonConverter(typeof(JsonStringEnumConverter<MailFieldKind>))]`. The names are stored, so a later change of the order does no harm.
  - `IsComplete` of `MailField`, `MailInput` and `MailTemplate`: false if any property, list entry or nested property is null, for `MailTemplate` also if `Id.IsInitialized()` is false. It checks nothing else. A comment says that properties missing in the JSON are null in spite of their type.
  - Equality by content with `Equals` and `GetHashCode` for `MailField`, `MailTemplate` and `MailTemplateList`, like `OrderLevelSettings`.
  - `MailTemplate.CreateExample`: new id, empty name and recipient, otherwise the content of R16. The raw string of the text ends with `.ReplaceLineEndings("\n")`, because its line ends follow the source file.
  - `MailRules` becomes `public static partial class` (generated regular expressions, each with a timeout of 1000 ms). Its limits are public constants: `MaxNameLength` 100, `MaxSubjectLength` 200, `MaxLabelLength` 100, `MaxPlaceholderLength` 50, `MaxOptions` 50, `MaxLineLength` 200, `MaxMultilineLength` 2000, `MaxNumber` 999_999, `MaxPositionLineLength` 500, `MaxTextLength` 10_000. Further constants: `DuplicatePlaceholder`, `DateFormat` = `yyyy-MM-dd`, `DatePlaceholder` = `datum`, `PositionsPlaceholder` = `positionen`, `PositionListPlaceholder` = `positionsliste`. Numbers in messages come from the constants.
  - `MailField.FindProblem` returns the first problem of label, placeholder, undefined kind (`Die Art ist unbekannt.`), options, default.
  - `MailTemplate.FindProblem` returns the first problem in this order, each with its prefix: incomplete (`Die Vorlage ist unvollständig.`), `Name: `, `Empfänger: `, `Betreff: `, more than 20 fields (`Es sind höchstens 20 allgemeine Felder erlaubt.`), more than 10 position fields (`Es sind höchstens 10 Felder je Position erlaubt.`), each field with `Feld „<label>“: ` including duplicate placeholders across both lists, `Zeile je Position: `, `Text: `.

  | Check | Messages in the order of the checks |
  | --- | --- |
  | single lines: name, subject, label, position line | missing or blank: `Bitte einen Namen eingeben.`, `Bitte einen Betreff eingeben.`, `Bitte eine Bezeichnung eingeben.`, `Bitte die Zeile je Position eingeben.`; line break: `Es ist nur eine Zeile erlaubt.`; then "characters" |
  | characters | too long: `Es sind höchstens 2.000 Zeichen erlaubt.` (number in German format); control characters except tab, CR and LF: `Der Text enthält unzulässige Steuerzeichen.` |
  | `CheckRecipient` | null or empty is valid; otherwise `Bitte genau eine E-Mail-Adresse eingeben oder das Feld leer lassen.` unless the address parsed by `MailAddress.TryCreate` equals the input regardless of case. Pattern: `GetRecipientError` in `OrderMailSettingsViewModel`, without trimming |
  | `CheckPlaceholder` | empty: `Bitte einen Platzhalter eingeben.`; syntax or length: `Erlaubt sind Kleinbuchstaben von a bis z, Ziffern und Unterstriche, am Anfang ein Buchstabe, höchstens 50 Zeichen.`; reserved: `„<name>“ hat in den Texten schon eine andere Bedeutung.`; `DuplicatePlaceholder` is `Den Platzhalter gibt es schon.` |
  | `CheckOptions` | other kind with options: `Nur eine Auswahl hat Einträge.`; none: `Bitte mindestens einen Eintrag eingeben.`; too many: `Es sind höchstens 50 Einträge erlaubt.`; repeated: `Jeder Eintrag darf nur einmal vorkommen.`; each as a single line of at most 200, blank: `Ein Eintrag darf nicht leer sein.` |
  | `CheckDefault` | empty is valid; date: only `MailField.Today`, otherwise `Als Vorgabe ist nur „heute“ möglich.`; choice: `Die Vorgabe muss einer der Einträge sein.`; all others like `CheckValue` |
  | `CheckPositionLine` | with position fields a single line; without them a line gives `Ohne Felder je Position gibt es keine Zeile je Position.` |
  | `CheckText` | blank: `Bitte einen Text eingeben.`; characters; with position fields but without their placeholder: `Der Text muss „positionen“ oder „positionsliste“ als Platzhalter enthalten.` |
  | `CheckValue` | yes/no first: `Bitte Ja oder Nein wählen.` unless `Ja` or `Nein`; blank: `Bitte ausfüllen.` if required, otherwise valid; text: single line; multiline: characters; number: `Erlaubt sind Zahlen von 0 bis 999.999 mit höchstens zwei Nachkommastellen.`; choice: `Bitte einen Eintrag der Liste wählen.`; date: `Bitte ein gültiges Datum eingeben.` |

- **Critical code** in `MailRules`:

  ```csharp
  // The keywords of Scriban have another meaning than a variable, at least at some places.
  private static readonly FrozenSet<string> ReservedNames = FrozenSet.Create(
      StringComparer.Ordinal,
      DatePlaceholder, PositionsPlaceholder, PositionListPlaceholder,
      "if", "else", "case", "when", "func", "with", "wrap", "do", "end", "for", "in", "ret", "while", "break", "continue",
      "readonly", "import", "capture", "tablerow", "this", "null", "true", "false");

  public static string SuggestPlaceholder(string? label)
  {
      string text = (label ?? string.Empty).Normalize(NormalizationForm.FormC).ToLowerInvariant()
                                           .Replace("ä", "ae", StringComparison.Ordinal)
                                           .Replace("ö", "oe", StringComparison.Ordinal)
                                           .Replace("ü", "ue", StringComparison.Ordinal)
                                           .Replace("ß", "ss", StringComparison.Ordinal)
                                           .Normalize(NormalizationForm.FormD);
      text = ForbiddenCharacters().Replace(CombiningMarks().Replace(text, string.Empty), "_").TrimStart('_', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
      return text[..Math.Min(text.Length, MaxPlaceholderLength)].TrimEnd('_');
  }

  private static bool IsNumber(string value)
      => decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number)
      && number is >= 0 and <= MaxNumber
      && decimal.Round(number, 2) == number;

  // A mention outside of the braces is plain text and would silently lose the positions.
  private static bool UsesPositions(string text)
      => text.Split("{{").Skip(1).Any(part => PositionsPattern().IsMatch(part.Split("}}")[0]));

  [GeneratedRegex(@"^[a-z][a-z0-9_]*\z", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, 1000)]
  private static partial Regex PlaceholderPattern();
  ```

  `ForbiddenCharacters` is `[^a-z0-9]+`, `CombiningMarks` is `\p{Mn}`, `PositionsPattern` is `\b(positionen|positionsliste)\b`.
- **Do not:** end the pattern of the placeholder with `$`. It would accept a line break at the end.
- **Run:** `dotnet test --project Src/ColloManager.Services.Tests/ColloManager.Services.Tests.csproj`
- **Expected:** 205 passed. New tests of the other projects still fail.

### [ ] Step 2: Share the rendering of the order mail

- **Files:** in `Src/CelloManager.Core/Logic`: `Mails/TemplateTextException.cs`, `Mails/TemplateText.cs`, `Mails/MailLink.cs` (create), `Foil/OrderMailRenderer.cs`, `Foil/OrderMailManager.cs` (modify)
- **Change:** a refactoring without any change of behavior. The order mail and the templates then use the same limits and links.
  - `TemplateTextException`: public sealed, constructor `(string message, Exception? innerException = null)`; its message is meant for the user.
  - `TemplateText`: internal static. Move `CreateContext` without the variables, the limits, parsing and `Describe` out of `OrderMailRenderer`.
    - `MaxLength` (100_000) and `MaxDuration` (2 s) are public, `MaxIterations` (10_000) is private.
    - `TemplateContext CreateContext(ScriptObject variables, CancellationToken cancellationToken)` with the settings used so far.
    - `string Render(string template, TemplateContext context, string? name = null)` returns the text with `\n` as line end and throws `TemplateTextException` for parser errors, `ScriptAbortException` and `ScriptRuntimeException` with the texts used so far. With a `name` each error starts with it: `Text, Zeile 3, Spalte 5: ...`; without one the message is the same as before.
  - `MailLink`: internal static. `MaxLength` (2000) and `OrderMail Create(string recipient, string subject, string body)` come from `CreateMail` in `OrderMailRenderer`; an `ArgumentException` of the builder becomes a `TemplateTextException` with the text used so far. `bool IsValidRecipient(string recipient)` comes from `OrderMailManager`.
  - `OrderMailRenderer.Render` keeps its signature, builds only its variables, calls `TemplateText` and `MailLink` and turns a `TemplateTextException` into the `ErrorMessage` named `Bestell-E-Mail`. `OrderMailManager` uses `MailLink.IsValidRecipient`.
- **Run:** `dotnet test --project Src/CelloManager.Core.Tests/CelloManager.Core.Tests.csproj`
- **Expected:** all `OrderMailRendererTests` and `OrderMailManagerTests` pass; only tests of `MailTemplateRendererTests` and `MailTemplateManagerTests` fail.

### [ ] Step 3: Render the templates

- **Files:** in `Src/CelloManager.Core/Logic/Mails`: `MailSample.cs` (create), `MailTemplateRenderer.cs` (modify)
- **Change:**
  - `MailSample`: internal static with `MailInput CreateFull(MailTemplate template, DateOnly today)` and `CreateMinimal` with the same parameters. Both create two equal positions if there are position fields, otherwise none.
    - Full: a date is today; otherwise the default if there is one; otherwise `1` for a number, `Nein`, the first option, `Beispieltext\nZweite Zeile` for multiline text and `Beispiel` for text.
    - Minimal: yes/no has the other value than the full sample, optional fields are empty, required ones as in the full sample.
  - `Render`: first checks that the input fits. The values of the general fields and of each position must match the fields exactly: same number, and for each field a value with the same placeholder and kind for which `MailRules.CheckValue` returns null. Without position fields there are no positions, otherwise 1 to `MailTemplate.MaxPositions`. If it does not fit: `Die Eingaben passen nicht mehr zur Vorlage, weil sie inzwischen geändert wurde. Bitte das Formular schließen und erneut öffnen.`
  - Then it renders and checks the subject: empty gives `Der Betreff ist mit diesen Eingaben leer.`, more than 200 characters `Der Betreff ist mit diesen Eingaben länger als 200 Zeichen.` Otherwise it returns `MailLink.Create`.
  - `Preview`: renders the full sample, then the minimal one, and returns the first. It does not check the length of the subject.
  - Both turn `TemplateTextException` into an `ErrorMessage` named `E-Mail`.
  - Every value becomes a string: blank is empty; numbers `"0.##"` in `de-DE`; dates `dd.MM.yyyy` invariant; otherwise unchanged. The variables are `KeyValuePair<string, object>`, put into a `ScriptObject` with `StringComparer.Ordinal`.
- **Critical code** in `MailTemplateRenderer`:

  ```csharp
  // The rendered lines and the input are only values of the next template, so that they are never executed themselves.
  private static MailPreview RenderTexts(MailTemplate template, MailInput input, DateOnly today)
  {
      using CancellationTokenSource timeout = new(TemplateText.MaxDuration);
      KeyValuePair<string, object>[] general =
      [
          new(MailRules.DatePlaceholder, FormatDate(today)),
          .. input.Values.Select(Format),
      ];

      string subject = TemplateText.Render(template.Subject, CreateContext(general, timeout.Token), "Betreff");
      KeyValuePair<string, object>[] positions = template.PositionFields.IsEmpty
          ? []
          :
          [
              new(MailRules.PositionsPlaceholder, RenderLines(template.PositionLine, general, input.Positions, timeout.Token)),
              new(MailRules.PositionListPlaceholder, new ScriptArray(input.Positions.Select(position => CreateObject(position.Values.Select(Format))))),
          ];
      string body = TemplateText.Render(template.Text, CreateContext([.. general, .. positions], timeout.Token), "Text");
      return new MailPreview(subject.ReplaceLineEndings(" ").Replace('\t', ' ').Trim(), body);
  }

  private static string RenderLines(string line, KeyValuePair<string, object>[] general, ImmutableList<MailPosition> positions, CancellationToken cancellationToken)
  {
      string lines = string.Join(
          '\n',
          positions.Select(position => TemplateText.Render(line, CreateContext([.. general, .. position.Values.Select(Format)], cancellationToken), "Zeile je Position")));
      return lines.Length <= TemplateText.MaxLength ? lines : throw new TemplateTextException("Die Zeilen der Positionen sind zusammen zu lang.");
  }

  private static TemplateContext CreateContext(IEnumerable<KeyValuePair<string, object>> values, CancellationToken cancellationToken)
  {
      TemplateContext context = TemplateText.CreateContext(CreateObject(values), cancellationToken);

      // These functions would execute the input as a template.
      if(context.BuiltinObject["object"] is ScriptObject functions)
      {
          functions.Remove("eval");
          functions.Remove("eval_template");
      }

      return context;
  }
  ```

- **Do not:** insert input or the rendered lines into a template text. They would be executed (R14).
- **Run:** the command of step 2
- **Expected:** all `MailTemplateRendererTests` pass; only `MailTemplateManagerTests` fail.

### [ ] Step 4: Store the templates

- **Files:** `Src/CelloManager.Core/Logic/Mails/MailTemplateManager.cs`, `Src/CelloManager.Core/Logic/LogicModule.cs` (modify)
- **Read first:** `Src/CelloManager.Core/Logic/Foil/OrderMailManager.cs`
- **Change:** remove the two `#pragma` lines of the stub.
  - `OptionKey` = `MailTemplates` (public constant). `Templates` is `options.Watch(OptionKey).Select(Read).DistinctUntilChanged()`.
  - `Read`: no entry gives an empty readable list. If deserializing `StoredMailTemplates` throws, or the list or an entry is null or not `IsComplete()`, it returns `new MailTemplateList([], false)` and logs a warning. No exception may leave the stream, because it would end the event connection of the browser.
  - `Save` as in the critical code. `Delete` uses the same gate, returns false without storing if the id does not exist, and logs.
  - Problem of a template: first `FindProblem()`, then `MailLink.IsValidRecipient` (`Empfänger: Diese Adresse wird nicht unterstützt.`), then the error of `MailTemplateRenderer.Preview`.
  - Problem of the list: unreadable (`Die gespeicherten Vorlagen sind nicht lesbar. Damit sie nicht überschrieben werden, wird nichts gespeichert.`); another id with the same trimmed name, `OrdinalIgnoreCase` (`Name: Eine andere Vorlage heißt schon so.`); a new id with 100 templates (`Es sind höchstens 100 Vorlagen möglich.`).
  - `Preview` checks rules, recipient and list and returns the result of the renderer, so that both methods report the same.
  - `CreateMail` uses the stored template. Without it: the message "unreadable" above, or `Die Vorlage gibt es nicht mehr. Sie wurde vermutlich inzwischen gelöscht.`
  - Errors of the manager itself are named `E-Mail-Vorlagen`. Today is the local date of the server.
  - Log only the id, never names, addresses, texts or error messages of the renderer: 10000 `MailTemplateSaved` (information), 10001 `MailTemplateDeleted` (information), 10002 `MailTemplateRejected` (debug), 10003 `MailTemplatesUnreadable` (warning), 10004 `MailFromTemplateFailed` (warning).
  - `LogicModule`: register `IMailTemplateManager` as singleton after `IOrderMailManager`.
- **Critical code:**

  ```csharp
  // All templates share one entry, so a change must not start from a state that another one is about to replace.
  private readonly SemaphoreSlim _mutationGate = new(1, 1);

  public async Task<ErrorMessage?> Save(MailTemplate template)
  {
      // Rendering may take seconds and does not depend on the other templates.
      if(FindTemplateProblem(template) is { } problem)
      {
          return Reject(problem);
      }

      await _mutationGate.WaitAsync().ConfigureAwait(false);
      try
      {
          MailTemplateList current = await Templates.FirstAsync();
          if(FindListProblem(current, template) is { } conflict)
          {
              return Reject(conflict);
          }

          await Store(current.Templates.RemoveAll(other => other.Id == template.Id).Add(template)).ConfigureAwait(false);
      }
      finally
      {
          _mutationGate.Release();
      }

      logger.LogInformation(new EventId(10_000, "MailTemplateSaved"), "The mail template {TemplateId} was saved", template.Id);
      return null;
  }
  ```

- **Do not:** read the current templates before entering the gate. Two browsers that save different templates would overwrite each other.
- **Run:** the command of step 2
- **Expected:** 525 tests, 519 passed, 6 skipped.

### [ ] Step 5: Connect server and client

- **Files:** `Host/Services/MailTemplateManagerApi.cs` (create), `Host/Services/EventsApiHelper.cs`, `Host/Program.cs`, `Client/Core/MailTemplateManagerApi.cs`, `Client/Core/EventApi.cs`, `Client/Core/ClientCoreConfig.cs` (modify); `Host` and `Client` as under "Scope"
- **Change in the host:**
  - `MailTemplateManagerApi` follows `OrderMailManagerApi` of the same folder with the base path `/api/mail-template-manager`:

    | Route | Body | Result |
    | --- | --- | --- |
    | `PUT /save` | `MailTemplate` | 200, 422 with the `ErrorMessage` |
    | `DELETE /delete/{id}` (`[FromRoute] EntityId id`) | none | 200, 404 if the manager returns false |
    | `POST /preview` | `MailTemplate` | 200 with `MailPreview`, 422 |
    | `POST /create` | `CreateMailRequest` | 200 with `OrderMail`, 422 |

    A template that is not `IsComplete()`, an uninitialized `TemplateId` and a missing or incomplete `Input` give 400 through `TypedResults.Problem` before the manager is called.
  - `Program.cs`: call `MailTemplateManagerApi.RegisterEndpoints(app)` after the order levels.
  - `EventsApiHelper`: inject `IMailTemplateManager` after `IOrderLevelManager` and send `Templates` with `SerializeC` as `SsEventNames.MailTemplates` before the update status.
- **Change in the client:**
  - `EventApi`: a `ReplaySubject<MailTemplateList>(1)`, an entry with `ReadValue` in `streams` and the property, all like `OrderLevelSettings`.
  - `MailTemplateManagerApi`: remove the two `#pragma` lines. `Templates` comes from `events`; the requests work like those of `OrderMailManagerApi`: 422 becomes the `ErrorMessage`, with `E-Mail-Vorlagen` as name of the fallback error. `Delete` returns false for 404. Other errors are thrown.
  - `ClientCoreConfig`: register `IMailTemplateManagerApi` with `api/mail-template-manager` (no leading slash) and `IMailTemplateManager` as scoped, after the order levels.
- **Run:** `dotnet test --project Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/CelloManager.UI.Hosting.Tests.csproj`
- **Expected:** 292 passed. UI tests still fail.

### [ ] Step 6: Create the view models

- **Files:** the seven view models in `Src/CelloManager.UI/ViewModels/Mails` (create), `Src/CelloManager.UI/ViewModels/Foil/OrderMailViewModel.cs`, `Src/CelloManager.UI/CelloManagerUI.cs` (modify)
- **Read first:** in `Src/CelloManager.UI/ViewModels/Foil`: `CustomOrderViewModel.cs`, `OrderLevelSettingsViewModel.cs`, `OrderLevelViewModel.cs`
- **Follow the pattern in:** these files for errors with `ToProperty`, commands with `CanExecute`, lists that dispose their rows and catching exceptions in commands. All view models are `sealed`, derive from `ViewModelBase` and have a method `ChangedInput()` of type `IObservable<Unit>` where others depend on their input. It emits at once on subscription and with every change.
- **Change:**
  - `OrderMailViewModel`: new public method `void Show(OrderMail mail)` with the two cases of `Open` (navigate to the link, or show the dialog); `Open` calls it.
  - `MailFieldViewModel`, one field in the editor. Created only through the static methods `CreateNew(ErrorDispatcher)` and `CreateExisting(MailField, ErrorDispatcher)`.
    - Input: `Label`, `Placeholder`, `Kind`, `IsRequired`, `OptionsText` (one entry per line), `DefaultText` (texts and choice), `DefaultNumber` (`decimal?`), `IsDefaultOn` ("Ja" or "heute"), `IsDuplicate` (set by the editor).
    - Errors: `LabelError`, `PlaceholderError` (also `MailRules.DuplicatePlaceholder`), `OptionsError`, `DefaultError`, all from `MailRules`.
    - `Title` is `Feld „<label>“` or `Neues Feld`; the static members `Kinds` (all kinds) and `GetKindName`, which returns `Text`, `Mehrzeiliger Text`, `Zahl`, `Auswahl`, `Datum`, `Ja/Nein`.
    - `ToField()` trims label and placeholder; options are empty for other kinds, otherwise trimmed without empty lines (`ReadOptions()`); `IsRequired` is false for yes/no; numbers are written invariantly; yes/no and date have an empty default if switched off.
    - A change of `Kind` clears all three defaults.
  - `MailFieldListViewModel(string title, ImmutableList<MailField> fields, int maxFields, ErrorDispatcher errorDispatcher)`, used for both lists: `Title`, `Fields`, `ToFields()`, commands `Add` (locked at `maxFields`), `Remove`, `MoveUp`, `MoveDown` (nothing happens at the ends). `ChangedInput()` also emits when the list changes.
  - `MailTemplateEditorViewModel(ErrorDispatcher errorDispatcher, IMailTemplateManager templateManager, MailTemplate template, Action close)`:
    - `Name`, `Recipient`, `Subject`, `PositionLine`, `Text` with their errors from `MailRules` (name, recipient and subject trimmed; the line always as if there were position fields, because it is only shown then); `GeneralFields` (`Allgemeine Felder`) and `PositionFields` (`Felder je Position`); `HasPositions`; `Problem`, the first reason of `FindProblem()`; `Rejection`; `PreviewedMail`, `IsPreviewOpen`; `IsDiscardDialogOpen`.
    - `ToTemplate()` keeps the id, trims name, recipient and subject, and has an empty position line without position fields.
    - `Save` and `Preview` are locked while `Problem` is set. Both clear `Rejection` first, show an `ErrorMessage` there and send exceptions to the `ErrorDispatcher`. A successful `Save` calls `close`.
    - `Cancel` calls `close` if `ToTemplate()` equals the state taken with `ToTemplate()` in the constructor, otherwise it opens the question. `ConfirmDiscard` closes, `KeepEditing` and `ClosePreview` close their dialogs.
    - The editor does not subscribe to the templates, so other browsers cannot change the input.
  - `MailInputViewModel(MailField field, ErrorDispatcher errorDispatcher)`, one field in the form: `Field`, `Text` (also choice, and date as `yyyy-MM-dd`), `Number` (`decimal?`), `IsOn`, `Error`, `IsValid` (computed directly, not from `Error`) and `ToValue()`. It starts with the default; the default `MailField.Today` becomes the date of `DateTime.Now`.
  - `MailPositionViewModel(ImmutableList<MailField> fields, ErrorDispatcher errorDispatcher)`: `Inputs`, `IsValid`, `ToPosition()`.
  - `MailFormViewModel(ErrorDispatcher errorDispatcher, IMailTemplateManager templateManager, OrderMailViewModel mail, MailTemplate template)`: `Title` (name of the template), `Inputs`, `HasPositions`, `Positions` (starts with one), `Rejection`; commands `AddPosition` (locked at 100), `RemovePosition` (locked at 1), `CreateMail` (locked until all input is valid). A mail goes to `mail.Show`, an `ErrorMessage` to `Rejection`, an exception to the `ErrorDispatcher`. The form stays as it is.
  - `MailTemplatesViewModel(ErrorDispatcher errorDispatcher, IMailTemplateManager templateManager, OrderMailViewModel mail)`, scoped:
    - `Templates` sorted by name with `StringComparer.CurrentCultureIgnoreCase`; `IsLoaded` (false until the first value); `IsUnreadable`; `Editor`; `Form`, `IsFormOpen`; `PendingDelete`, `IsDeleteDialogOpen`.
    - Commands `Create` (locked if not loaded, unreadable or 100 templates), `Edit`, `Use`, `CloseForm`, `Delete`, `CancelDelete`, `ConfirmDelete`. False from the manager's `Delete` needs no message. A new form or editor disposes the previous one.
    - `Reset()` closes editor, form and dialogs. The view model outlives the page, but leaving the page discards the input.
  - `CelloManagerUI.Register`: `MailTemplatesViewModel` as scoped.
- **Critical code** in `MailFieldViewModel`; `_suggestion` is an empty string for a new field and null for an existing one. Subscribe to label and kind with `Skip(1)`, otherwise the start values trigger it:

  ```csharp
  // Follows the label until the placeholder is entered by hand.
  private void SuggestPlaceholder(string? label)
  {
      if(_suggestion is null || !string.Equals(Placeholder ?? string.Empty, _suggestion, StringComparison.Ordinal))
      {
          return;
      }

      _suggestion = MailRules.SuggestPlaceholder(label);
      Placeholder = _suggestion;
  }
  ```

  In `MailTemplateEditorViewModel`, called for every change of the input:

  ```csharp
  private void ReviewInput()
  {
      MailFieldViewModel[] fields = [.. GeneralFields.Fields, .. PositionFields.Fields];
      foreach (IGrouping<string, MailFieldViewModel> group in fields.GroupBy(field => field.Placeholder?.Trim() ?? string.Empty, StringComparer.Ordinal))
      {
          bool isDuplicate = group.Skip(1).Any();
          foreach (MailFieldViewModel field in group)
          {
              field.IsDuplicate = isDuplicate;
          }
      }

      HasPositions = !PositionFields.Fields.IsEmpty;
      Problem = ToTemplate().FindProblem();
  }
  ```

  In `MailFormViewModel`; `StartWith` covers a template without any field:

  ```csharp
  private IObservable<bool> CanCreateMail()
      => Inputs.Select(input => input.ChangedInput())
               .Merge()
               .Merge(Observable.Switch(this.WhenAnyValue(m => m.Positions)
                                            .Select(positions => positions.Select(position => position.ChangedInput()).Merge().StartWith(Unit.Default))))
               .Select(_ => Inputs.TrueForAll(input => input.IsValid) && Positions.TrueForAll(position => position.IsValid));
  ```

- **Do not:** name a lambda parameter `field` inside a property accessor; it is a keyword there.
- **Run:** `dotnet build Src/CelloManager.UI/CelloManager.UI.csproj`, then `dotnet test --project Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj`
- **Expected:** the build has no errors; the same 64 tests fail as before.

### [ ] Step 7: Create the page

- **Files:** the seven components in `Src/CelloManager.UI/Components/Mails` (create); in `Src/CelloManager.UI`: `Pages/Emails.razor`, `Pages/Emails.razor.cs`, `_Imports.razor`, `Layout/MainLayout.razor`, `Components/Foil/OrderMailDialog.razor` (modify)
- **Read first:** `.claude/skills/flare-blazor/SKILL.md`; in `Src/CelloManager.UI`: `Pages/Orders.razor`, `Components/Foil/CustomOrderDialog.razor`, `Components/Foil/OrderLevelRow.razor`, `Components/Foil/OrderLevelSettingsPanel.razor`, `Components/Foil/FoilEditorPanel.razor` (delete dialog)
- **Change:** components inherit from `ReactiveComponentBase<TViewModel>` and get their view model as parameter. All fields are `Immediate`. Required fields have `Required`. Rows in a loop use the view model as `@key`.
  - `_Imports.razor`: `CelloManager.UI.ViewModels.Mails` and `CelloManager.UI.Components.Mails`. Without them Razor renders unknown elements with only the warning RZ10012.
  - `MainLayout`: `<FlareNavLink Href="emails">E-Mails</FlareNavLink>` directly before "Optionen".
  - `OrderMailDialog`: parameter `Title` with the default `Bestell-E-Mail`.
  - `Emails.razor`: `@page "/emails"`, inherits from `ReactiveInjectableComponentBase<MailTemplatesViewModel>`, page title `E-Mails`. It shows `MailTemplateEditor` (with the view model as `@key`) while `Editor` is set, otherwise `MailTemplateCards`, and always `<OrderMailDialog Title="E-Mail"/>`. `OnInitialized` in `Emails.razor.cs` calls `ViewModel?.Reset()` before the base method.
  - `MailTemplateCards`, arranged like `Orders.razor`:
    - centered button `Neue Vorlage`;
    - if unreadable an error alert: `Die gespeicherten Vorlagen sind nicht lesbar. Damit sie nicht überschrieben werden, lassen sich keine neuen anlegen. Einzelheiten stehen im Protokoll des Servers.`;
    - otherwise, if loaded and empty, a `FlareEmptyState`: `Noch keine Vorlagen`, `„Neue Vorlage“ legt die erste an. Danach entsteht aus ihr mit „Verwenden“ eine E-Mail.`;
    - one card per template (`@key` is the id, `MaxWidth="100%"`, header with `Style="overflow-wrap: anywhere"`) with the buttons `Verwenden` (Tonal), `Bearbeiten` and `Löschen` (Text) and the labels `<name> verwenden`, `<name> bearbeiten`, `<name> löschen`;
    - dialog `Vorlage löschen?` with `„<name>“ wird endgültig gelöscht.`, `Abbrechen` and `Löschen`;
    - dialog with the title of the form, `CloseOnScrimClick="false"`, `MailForm` with the form as `@key`, `Schließen` and `E-Mail erstellen` (its `CommandHelper` also has the form as `@key`).
  - `MailTemplateEditor`: a column with `MaxWidth="60rem"` and `Style="margin-inline: auto"`: `Name`; `Empfänger` with the helper text `Leer lassen, um ihn erst im Mailprogramm einzutragen`; `Betreff`; both `MailFieldList`; `Zeile je Position` only if `HasPositions`; `Text` as text area with 12 rows; `MailPlaceholderHelp`; `Problem` as info alert; `Rejection` as error alert with `Style="white-space: pre-line"`; buttons `Speichern` (Filled), `Vorschau` (Outlined), `Abbrechen` (Text). Dialog `Vorschau` with the read-only fields `Betreff` and `Text` and `Schließen`. Dialog `Änderungen verwerfen?` with `Die Änderungen an der Vorlage sind noch nicht gespeichert.`, `Weiter bearbeiten` and `Verwerfen`.
  - `MailFieldList`: title, one `MailFieldRow` per field, button `Feld hinzufügen`. It passes the buttons of a row as fragment `ActionsContent`, which the row renders, as `RemoveContent` in `OrderLevelRow`: icons `ExpandLess`, `ExpandMore` and `Delete`, tooltips `Nach oben`, `Nach unten`, `Entfernen`, labels `<Title> nach oben`, `<Title> nach unten`, `<Title> entfernen`. The first and last field cannot move further.
  - `MailFieldRow`: an outlined `FlarePaper` with `role="group"` and `aria-label` = `Title`. First line `Bezeichnung`, `Platzhalter` and the `FlareSelect` `Art`; for a choice a text area `Einträge` with the helper text `Ein Eintrag je Zeile`; last line the default, the switch `Pflicht` (not for yes/no) and the buttons. The default has the label `Vorgabe` and is a text field, text area, `FlareNumericField` with `decimal?`, or a `FlareSelect` of `ReadOptions()` with `NullOption="Keine"`; for a date it is the switch `Vorgabe: heute`, for yes/no `Vorgabe: Ja`. Use `@switch` in the markup.
  - `MailForm`: one `MailInputField` per general field; if there are positions the title `Positionen`, one row per position with `role="group"`, `aria-label` `Position <n>` and a delete button `Position <n> entfernen`, and the button `Position hinzufügen`; `Rejection` as error alert as above.
  - `MailInputField`: the control of the kind with the label of the field and a parameter `Style`; choice with `Placeholder="Bitte wählen"` and, if optional, `NullOption="Keine Auswahl"`; date as `FlareTextField` with `Type="date"`; yes/no as switch.
  - `MailPlaceholderHelp`: a closed `FlareAccordionPanel` `Platzhalter und Beispiele` with the table of R12 as `FlareTable TItem="object"` (columns `Platzhalter`, `Inhalt`, `Erlaubt in`) in a container that scrolls sideways, the sentence that all values are texts, and three examples in `Mono`: `{{ if express == "Ja" }}...{{ end }}`, `{{ if hinweis != "" }}...{{ end }}` and a loop over `positionsliste`. Put the examples into constants in `@code`.
- **Critical code:** fields that share a line. Text inputs have a large intrinsic width and would otherwise wrap early:

  ```razor
  Style="flex: 1 1 11rem; min-width: 0"
  ```

  In the rows of `MailForm` the basis is `10rem`.
- **Run:** `dotnet test --project Src/CelloManager.UI.Tests/CelloManager.UI.Tests.csproj` and `dotnet build Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/CelloManager.UI.Hosting.csproj`
- **Expected:** 374 passed; no error and no warning `RZ10012`.

### [ ] Step 8: Update the documentation

- **Files:** `AGENTS.md`, `CHANGELOG.md`, `docs/service-specification.md`, `docs/features/app-layout.md`, `docs/features/live-updates.md` (modify)
- **Change:**
  - `AGENTS.md`: add `/api/mail-template-manager` after `/api/order-mail-manager` in the list of routes, and the area `Mails` after `Logging` in the sentence about `Components` and `ViewModels`.
  - `docs/service-specification.md`: in "Used ranges" add `10000 mail templates` after `9000 order levels`. In the point about settings that apply to all clients, add that an entry that is changed piece by piece needs a gate around reading and storing and must not be replaced while it is unreadable, as in `MailTemplateManager`.
  - `docs/features/app-layout.md` (German): in the table of pages a row `E-Mails`, `emails`, `[E-Mail-Vorlagen](email-templates.md)` before "Optionen".
  - `docs/features/live-updates.md` (German), R1: add `die E-Mail-Vorlagen` after `die Einstellungen der Bestell-E-Mail`.
  - `CHANGELOG.md` (German): one entry at the end of `### Neu` under `## [Unveröffentlicht]`: the new page „E-Mails“ creates mails from own templates, for example to order other supplies; a template has own fields and any number of positions; „Verwenden“ opens a form and then the mail program; the templates apply to all browsers.
- **Do not:** change `docs/features/email-templates.md`. Its status is set by the reviewer.
- **Run:** `git diff --stat -- AGENTS.md CHANGELOG.md docs`
- **Expected:** exactly these five files.

### [ ] Step 9: Verify everything

- **Run:** the four test commands, `git diff 28e68b3424c78b935a03cf7a3d1881abeed9bcb5 -- Src/ColloManager.Services.Tests Src/CelloManager.Core.Tests Src/CelloManager.UI.Tests Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` and `git grep -n -e NotImplementedException -- Src/ColloManager.Services Src/CelloManager.Core/Logic Src/CelloManager.UI Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`
- **Expected:** 205, 519 (6 skipped), 374 and 292 passed; the other two commands print nothing.

## UI checks for phase 7

Not part of the implementer's steps. Start the host with `--DatabaseDirectory=C:\Temp\cello` and use an HTTP address other than `localhost`. Check once on the first visit (server) and once after a reload (WebAssembly).

1. Menu entry, hint without templates, cards with a short and a very long name, in a wide window and at 375 px without sideways scrolling.
2. Editor: three fields share a line in a wide window and wrap at 375 px. All kinds can be chosen; moving, removing and the suggested placeholder work with mouse and keyboard. The help is readable in light and dark mode.
3. Form: a date can be typed (`15012027`) and picked; calendar and hints are in German. A number shows a decimal comma. Errors disappear with valid input.
4. "Vorschau" shows subject and text. A wrong placeholder gives a message with text, line and column.
5. A text over 2000 characters opens the dialog above the form. Escape closes only the upper dialog, and the form keeps its input.
6. Changes in one browser appear in a second one; an open editor or form there keeps its input.
7. "Abbrechen" asks only after a change; leaving through the menu does not ask.
8. The order mail on "Bestellungen" still works, and its dialog is titled "Bestell-E-Mail".
9. The mail program opens with recipient, subject, umlauts and line breaks. An agent cannot perform this check.

## Handover

Leave all changes uncommitted on `task/email-templates`. Report the changed files, the result of every check, deviations and open points, with the UI checks as open. Then stop.

The reviewer follows phases 6 to 8 of `Workflow.md`, including `security-review` because endpoints are added and templates of users are executed, and additionally:

- sets the status of `docs/features/email-templates.md` to `implemented`;
- moves this plan to `plans/done/` in the same commit.

Commit message, to be adjusted if another model implemented the plan:

```text
Create e-mails from templates

The new page "E-Mails" manages templates with own fields and turns them,
through a form, into a mail in the mail program. The templates are
stored in the existing table of options and apply to all browsers.

Input reaches the templates only as values and the functions of Scriban
that execute text are removed, so that input is never executed. All
templates share one stored entry, so changes are serialized, and an
unreadable entry is never overwritten. The order mail shares the limits
and the link, its behavior is unchanged.

Co-Authored-By: Claude Sonnet 5.6 <noreply@anthropic.com>
```

## Completion checklist

- [ ] R1 to R20, the error cases and the storage: acceptance tests pass unchanged (steps 1 to 7)
- [ ] Order mail and other existing behavior: all other tests give their baseline result (steps 2 and 9)
- [ ] No stub left, no `RZ10012` (steps 7 and 9)
- [ ] Changelog and documentation updated, status left to the reviewer (step 8)
- [ ] UI checks reported as open
