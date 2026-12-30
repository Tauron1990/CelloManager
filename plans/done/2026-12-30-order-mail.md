# Order mail

- **Status:** implemented and verified. The manual UI checks are open.
- **Recommended implementer:** Opus, because step 1 changes the concurrency of the stored options.
- **Goal:** A button on every order card opens a ready mail in the user's mail program. Optionally this happens directly after ordering. The text comes from a Scriban template in the options.
- **Specification:** [docs/features/order-mail.md](../../docs/features/order-mail.md), R1 to R9

## Acceptance criteria

| Requirement | Criterion | Test |
| --- | --- | --- |
| R1, R2 | `E-Mail` after `Abschließen` on each card opens the mailto link of that order, repeatedly, and books nothing | `OrderMailTests.ButtonOpensTheMailOfItsOrderAsOftenAsWanted`, `OrderMailRendererTests.LinkContainsRecipientSubjectAndEncodedText`, `OrdersPageTests.CardListsTheSpoolsPerCategoryAndTheTotal` (regression guard) |
| R3 | A link over 2000 characters omits the text; a dialog shows it read-only with a link without text | `TooLongLinkOmitsTheText`, `LongMailIsShownForCopying` |
| R4 | The options tab `Cello Manager` edits the shared settings; other browsers follow without losing unsaved input | `OrderMailSettingsTests`, `OrderMailApiTests.SettingsArriveInEveryBrowser` |
| R5, R6 | Variables `anrede`, `datum`, `gesamt`, `kategorien` and the default template | `DefaultTemplateListsTheFoilsLikeTheCard`, `EveryVariableIsAvailableIndependentOfTheServerCulture` |
| R7 | Syntax errors, unknown names and excessive templates are rejected with their position; stored settings stay | `MistakeIsReportedWithItsPosition`, `ExcessiveTemplateIsStopped`, `InvalidTemplateIsRejected`, `RejectionIsShownAndKeepsTheInput` |
| R8 | Validation of recipient, subject, salutation and template on client and server | `Invalid...IsRejected`, `LengthsAreLimited`, `InvalidInputCannotBeSaved` |
| R9 | With the switch on, ordering opens the mail of the own order; off by default; a failed mail keeps the order | `OrderMailTests.Ordering...`, `NothingToOrderOpensNoMail`, `FailedMailStillReportsThePlacedOrder` |
| Limits | Restart, concurrent first save, unreadable entry, completed order, status codes | `OrderMailManagerTests`, `OrderMailApiTests` |

## Scope

- **Modify in `NewUI/`:** `OptionEntry`, `OptionsRepository`, `SpoolRepository` (read only lookup), `LogicModule`, host `Program.cs` and `EventsApiHelper`, client `EventApi` and `ClientCoreConfig`, `CelloManagerUI`, `FoilsViewerViewModel`, `FoilsViewer.razor`, `Orders.razor`, `OrdersViewModel`, `Options.razor`.
- **Implement the stubs:** `OrderMailRenderer`, `OrderMailManager`, client `OrderMailManagerApi`.
- **Create:** host `Services/OrderMailManagerApi.cs`; `OrderMailViewModel`, `OrderMailSettingsViewModel`, `OrderMailDialog.razor`, `OrderMailSettingsPanel.razor` in `CelloManager.UI`.
- **Unchanged:** database schema, delivery check, ordering rules. No new packages: Core already references Scriban 7.7.0 and obo.MailtoBuilder 1.1.0.
- **Out of scope:** sending by the server, a "sent" state, a preview, Scriban in the subject.

## Rules for this task

- Never open a real database (`%APPDATA%\Tauron\CelloManager`) or start the host against it. Do not build `CelloManager.slnx`.
- Everything must work over plain HTTP: no `navigator.clipboard`.
- Do not log addresses or texts of the mail.
- MVVM, commands through `CommandHelper`, functions under 40 lines, German UI texts.
- Leave `CelloManager.sln - Kopie.DotSettings` and `NewUI/CelloManager.UI.Host/CelloManager.UI.Host.csproj` untouched. Do not push.
- Stop rules: work in order; stop if the code contradicts the plan; at most two corrections per failed check; never change an acceptance test; no changes outside the scope; leave the working tree as it is when stopping.

## Acceptance tests

- **Task branch:** `task/order-mail`; **base branch:** `master`
- **Commit:** `bcdad26e9b9f0e35eb4912d8ca1e1bfcdc174e0e`
- **Protected files:** `OrderMailSerializationTests.cs`, `OrderMailRendererTests.cs`, `OrderMailManagerTests.cs`, `OrderMailApiTests.cs`, `OrderMailTests.cs`, `OrderMailSettingsTests.cs`, `FakeOrderMailManager.cs` and the adapted fixtures in the test projects
- **Before the implementation:** Services 35 passed; Core 117 passed, 35 failed; UI 166 passed, 18 failed; Hosting 168 passed, 8 failed (two of them `EventReconnectTests`, because the new stream is not read yet). `OrderingOpensNothingByDefault` and `NothingToOrderOpensNoMail` are regression guards.
- **Command:** `dotnet test --project <project>` for the four test projects below `NewUI`

## Steps

### [x] Step 1: Store and observe one option

`OptionEntry.CreateId(string name)`; `OptionsRepository.Watch(string key)` returns `IObservable<Optional<OptionEntry>>` that starts with the current state (`Connect(suppressEmptyChangeSets: false)`, then `DistinctUntilChanged`). Do not use `StartWith`: subscribers would briefly see the default. `AddOrUpdate` runs inside a `SemaphoreSlim`, because two first saves would otherwise both insert. `SpoolRepository.LookUpOrder(EntityId)` reads the cache.

### [x] Step 2: Render and manage the mail

Renderer: context only from `ScriptObject` and `ScriptArray`; `StrictVariables`, `EnableRelaxedMemberAccess = false`, output limit with `Throw`, two second token, no template loader; positions are reported one-based. The link comes from `MailtoBuilder`, which also validates the address. Manager: validation with a trial order, event ids 6000 and up, default settings with a warning for an unreadable entry. **Expected:** Core tests all pass.

### [x] Step 3: Connect server and client

Endpoints `GET /api/order-mail-manager/create/{orderId}` (200 or 422) and `POST /settings` (200, 400, 422), the stream `OrderMailSettings`, the proxy and all registrations. **Expected:** Hosting tests all pass.

### [x] Step 4: Build the user interface

`OrderMailViewModel.Open(EntityId)` never throws, navigates to short links and shows `OrderMailDialog` for long ones; both pages use it. `FoilsViewerViewModel` calls it after the snackbar if `OpenOnOrder` is set. The settings form loads incoming settings only while it has no unsaved input. **Expected:** UI tests all pass.

### [x] Step 5: Finish

Update `docs/service-specification.md` (event ids, stored options), set the specification to `implemented`, run all tests, build the host without errors and `RZ10012`, do the final review of `AGENTS.md`, move this plan to `plans/done/`, commit and merge into `master`.

## Manual UI checks for the user

Over the HTTP address of the server, not `localhost`:

- [ ] `E-Mail` opens the mail program; umlauts and line breaks are correct.
- [ ] With the switch on, `Bestellen` opens it without a disturbing question of the browser.
- [ ] The text of a long order can be selected and copied in the dialog.
- [ ] Form and dialog are usable at about 360 px width and with the keyboard.
- [ ] A changed template appears in a second browser.
