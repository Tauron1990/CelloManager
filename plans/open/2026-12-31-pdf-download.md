# PDF download

- **Status:** `ready`
- **Recommended implementer:** `Sonnet`, because every layer follows the order mail family and the only critical parts, the one-time setup and serialized use of the PDF library, wrapping long names and the German formatting, are given as code that was compiled and tested against the acceptance tests.
- **Goal:** Users save the foil stock, an inventory count list and open orders as PDF files, from a new card on the dashboard and from the page "Bestellungen".
- **Specification:** [docs/features/pdf-download.md](../../docs/features/pdf-download.md) R1 to R11 and its error cases

## Acceptance criteria

`List`, `Order`, `Manager`, `Api`, `UI` and `Json` stand for the test classes under "Acceptance tests".

| Requirement | Criterion | Check |
| --- | --- | --- |
| R1 | "Bestandsliste" and "Inventurliste" are enabled only if there is at least one foil, "Bestellungen" only if at least one order is open. "Alle als PDF" appears only if at least one order is open. The number of open orders updates without reloading and is "0" while it is unknown | UI `DashboardShowsTheCardBesideTheFoils`, `NumberOfOpenOrdersFollowsOtherClients`, `ListsNeedAFoilAndOrdersAnOpenOrder`, `ListsAreLockedUntilTheNumberOfFoilsIsKnown`, `AllOrdersAreOfferedOnlyWithAnOpenOrder` |
| R2 | While a PDF is created, all PDF buttons in this browser are locked; afterwards they work again, also after an error | UI `AllButtonsAreLockedWhileAFileIsCreated`, `FailureIsReportedAndCanBeRepeated` |
| Behavior 3 | A click saves the file; there is no success message | UI `DashboardButtonSavesItsFileWithoutAMessage`, `ButtonOnTheCardSavesItsOrder` |
| R3 | The stock list has all foils with "Name", "Anzahl", "Benötigt"; the count list additionally has the empty column "Gezählt" with space for writing | List `StockListShows...`, `CountListHasAnAdditionalEmptyColumn`, `CountedAmountsHaveSpaceForWriting` |
| R4 | One headed section per category; sorting as in the foil view; no needed amount is "–", a needed amount of 0 is "0" | List `StockListShows...` |
| R5 | The heading is "Folienbestand" or "Inventurliste" with date and time of creation; at the end "Gesamt: 7 Rollen" or "Gesamt: 1 Rolle" | List `StockListShows...`, `CountListHas...`, `TotalCountsTheRolls` |
| R6 | An order has the heading "Bestellung vom" with date and time of the order, one section per category with "Name" and "Menge", and the total | Order `OrderShowsItsFoils...`, `OneRollUsesTheSingular` |
| R7 | In the PDF of all orders each one starts on a new page, the newest first | Order `EveryOrderStartsOnANewPageWithTheNewestFirst`; Manager `FilesContainTheRequestedData` |
| R8 | A4 portrait; column headings repeat on following pages; footer "Seite x von y", counted over the whole file; long names wrap and are not cut | List `FooterNames...`, `LongListContinues...`, `LongNames...`, `LongCategories...`; Order `PagesAreCounted...`, `LongNames...`; UI check 5 |
| R9 | File names `Folienbestand-`, `Inventurliste-`, `Bestellungen-yyyy-MM-dd.pdf` (day of creation) and `Bestellung-yyyy-MM-dd-HHmm.pdf` (time of the order) | Manager `FilesAreNamedAfterTheLocalTimeOfTheServer` |
| R10 | Times are the local time of the server; numbers, dates, texts are German whatever the browser's language is | Manager `FilesAreNamed...`; List and Order `LanguageOfTheCallerChangesNothing` |
| R11 | All numbers of a file come from one state; creating changes no data | Manager `ListsWaitForAChangeThatIsBeingStored`, `CreatingFilesChangesNothing` |
| Errors: order closed, no foils, no open orders | Snackbar with the text of the specification, no file | Manager `MissingDataIsReportedWithTheReason`, `FoilsAndOrdersAreIndependent`; Api `ClientProxy_ReturnsTheReasonForAMissingFile`, `MissingData_IsUnprocessableWithTheReason`; UI `ReasonForAMissingFileIsReported` |
| Error: server unreachable or creation fails | Snackbar with the error, a new attempt is possible | UI `FailureIsReportedAndCanBeRepeated` |
| Error: several browsers at once | Each gets its complete file | Manager `SimultaneousRequestsAllGetACompleteFile` |
| Contract | The file reaches the client unchanged | Json; Api `ClientProxy_ReturnsTheFilesOfTheServer`, `MalformedOrderId_IsABadRequest` |

## Scope

- **Modify:**
  - `Src/ColloManager.Services/SerializerContext.cs`
  - `Src/CelloManager.Core`: `CelloManager.Core.csproj`, `Logic/LogicModule.cs`; replace the stubs `PdfRenderer.cs`, `FoilListDocument.cs`, `OrderDocument.cs`, `DocumentManager.cs` in `Logic/Foil/Documents`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Program.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core`: `ClientCoreConfig.cs`, `DocumentManagerApi.cs` (stub)
  - `Src/CelloManager.UI`: `CelloManagerUI.cs`, `Pages/Dashboard.razor`, `Pages/Orders.razor`, `ViewModels/Foil/OrdersViewModel.cs`
  - `CHANGELOG.md`, `AGENTS.md`, `docs/service-specification.md`, `docs/features/orders.md`, `docs/features/app-layout.md`
- **Create:**
  - `Src/CelloManager.Core/Logic/Foil/Documents`: `GermanFormat.cs`, `DocumentLayout.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/DocumentManagerApi.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core/IDocumentManagerApi.cs`
  - `Src/CelloManager.UI/ViewModels/Foil/PdfDownloadViewModel.cs`, `Src/CelloManager.UI/Components/Foil/PdfDownloadCard.razor`
- **Already complete, do not change:** `IDocumentManager.cs`, `PdfFile.cs`, `PdfFileResult.cs` in `Src/ColloManager.Services/Logic/Foil/Documents`, and the registration of `IDocumentManager` in `ClientCoreConfig`.
- **Unchanged:** database, event stream, `SpoolRepository`, `ReadySpoolSorter`, the content of the foil card on the dashboard, `docs/features/pdf-download.md` (the reviewer sets its status), `README.md` (it does not describe the pages), the license.
- **Out of scope:** everything listed under "Abgrenzung" in the specification.

## Decisions, facts and assumptions

- **Facts:**
  - `PDFsharp-MigraDoc` 6.5.1 is AGPL-3.0-only like this repository. It is already referenced for the tests; `QuestPDF` is still referenced and used by no code.
  - The library requires the choice of the license and the access to the Windows fonts before its first use, and no guarantee of thread safety was found. Both are process-wide, so `PdfRenderer` is static and renders one document at a time.
  - MigraDoc breaks lines only at blanks; a longer word runs into the next column. It also breaks at zero-width spaces (U+200B), which are invisible. They are inserted only into words of more than 20 characters, because 20 of the widest letters fit into the narrowest name column (8.5 cm), so ordinary words are never divided. Checked with rendered pages.
  - `ReadySpoolSorter` depends on `CurrentCulture` and `CurrentUICulture`: English reads "2,5" as 25. On the first visit the user interface calls `DocumentManager` directly on the server with the language of the browser, so the builders switch to German themselves.
  - `TimeProvider` is already registered as a singleton by `UpdateModule`.
  - Rendering 3000 foils took less than half a second.
  - The download works while the user interface runs on the server (tried with a trial implementation over HTTP on `127.0.0.1`). WebAssembly has not been confirmed; UI check 3 covers it.
- **Assumptions (details not in the specification):** the second line of a foil list is `Stand: 31.12.2026 14:05`; numbers have the German thousands separator (`1.234`); "in diesem Browser" means one open tab, because each tab has its own user interface.
- Characters that Arial does not contain, for example Chinese ones, appear as empty boxes. This is accepted.
- There are no blockers.

## Rules for this task

- Never open the real databases (`%APPDATA%\Tauron\CelloManager`). The implementer does not need to start the host. Tests use disposable databases.
- Everything must work over plain HTTP and both on the server and in WebAssembly: no static or singleton state in `CelloManager.UI`, every stream of a manager through `ObserveOnUserInterface()`, no threads there, `ConfigureAwait(true)` in view models.
- MVVM: state and checks in the view model, commands through `CommandHelper`. Exceptions never escape a command; they go to `ErrorDispatcher.Send`.
- Flare parameters: use only those that already occur in the repository or in this plan. Unknown ones are ignored without an error.
- In-app paths and REST base paths have no leading slash.
- Identifiers and comments in English, visible texts in German, functions under 40 lines, constructor injection, file-scoped namespaces, nullable enabled.
- Do not commit, push, merge or move this plan.

### Stop rules

1. Work through the steps in order. Do not start a step before the previous check has passed.
2. If a named file, symbol or anchor text is missing or ambiguous, or the code contradicts the plan, stop and report. Do not guess or redesign.
3. If a check fails, make at most two corrections, only within the code of the current step. Then stop and report the command and its complete error output.
4. Never change, skip or delete an acceptance test. Change another test only if the step says so. If an acceptance test seems wrong or cannot be satisfied, stop and report why.
5. Do not change files outside the scope, add packages or fix unrelated problems. Report them instead.
6. When stopping, leave the working tree as it is. Do not reset, restore or delete anything.

## Acceptance tests

- **Task branch:** `task/pdf-download`; **base branch:** `develop`
- **Commit:** `697b45e50a75102f7c4a2a731eb534cace0fb13b`
- **Protected files:**
  - `Src/ColloManager.Services.Tests/PdfFileSerializationTests.cs` (Json)
  - `Src/CelloManager.Core.Tests/Documents`: `FoilListDocumentTests.cs` (List), `OrderDocumentTests.cs` (Order), `DocumentManagerTests.cs` (Manager), `DocumentText.cs`, `PdfContent.cs`
  - `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/DocumentApiTests.cs` (Api)
  - `Src/CelloManager.UI.Tests`: `PdfDownloadTests.cs` (UI), `FakeDocumentManager.cs`, `EditorTestContext.cs`, `OrderTestContext.cs`
- **Command:** in Git Bash from the repository root, first `dotnet build CelloManager.slnx`, then the test program of the project, for example `timeout 280 Src/CelloManager.UI.Tests/bin/Debug/net11.0/CelloManager.UI.Tests.exe </dev/null`. Below, "test program" of a project means this scheme.

| Project | Before the tests | Now | Why they fail | After the implementation |
| --- | --- | --- | --- | --- |
| `Src/ColloManager.Services.Tests` | 39 passed | 40, 1 failed | `NotSupportedException`: `PdfFile` is not registered | 40 passed |
| `Src/CelloManager.Core.Tests` | 306 passed | 337, 31 failed | `NotImplementedException` of the stubs | 337 passed |
| `Src/CelloManager.UI.Tests` | 268 passed | 282, 14 failed | Card, text or buttons not found | 282 passed |
| `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests` | 241 passed | 248, 7 failed | 404 instead of 422 or 400; `NotImplementedException` of the proxy | 248 passed |

There are no regression guards among them. The planner made all of them pass with a trial implementation in a temporary worktree, which has been removed.

## Preflight

1. `git branch --show-current` prints `task/pdf-download`.
2. `git status --short` prints nothing.
3. `git diff 697b45e50a75102f7c4a2a731eb534cace0fb13b -- Src` prints nothing.
4. The build succeeds and the four test programs give the numbers in column "Now".

## Steps

### [ ] Step 1: Register the network type

- **Files:** `Src/ColloManager.Services/SerializerContext.cs` (modify)
- **Change:** add `[JsonSerializable(typeof(PdfFile))]` after the line for `OrderMail`, with `using ColloManager.Services.Logic.Foil.Documents;`. `PdfFileResult` is not registered; it never crosses the network.
- **Run:** `dotnet build CelloManager.slnx`, then the test program of `ColloManager.Services.Tests`
- **Expected:** 40 passed. All other acceptance tests still fail.

### [ ] Step 2: Build and render the documents

- **Files:** in `Src/CelloManager.Core`: `CelloManager.Core.csproj` (modify); in `Logic/Foil/Documents`: `PdfRenderer.cs`, `FoilListDocument.cs`, `OrderDocument.cs` (replace the stubs, signatures stay), `GermanFormat.cs`, `DocumentLayout.cs` (create)
- **Read first:** `Src/ColloManager.Services/ReadySpoolSorter.cs`, `Src/CelloManager.Core/Logic/Foil/OrderMailRenderer.cs`, the tests List and Order
- **Change in the project file:** remove the line of `QuestPDF`.
- **`PdfRenderer`:** critical code below. It needs `MigraDoc.DocumentObjectModel`, `MigraDoc.Rendering`, `PdfSharp` and `PdfSharp.Fonts`. Comment why the static constructor and the gate are there, and that `Task.Run` keeps the dispatcher of a server-side user interface free.
  ```csharp
  private static readonly SemaphoreSlim Gate = new(1, 1);

  static PdfRenderer()
  {
      PdfSharpLicense.SetAgplLicense();
      GlobalFontSettings.UseWindowsFontsUnderWindows = true;
  }

  public static async Task<byte[]> Render(Document document)
  {
      await Gate.WaitAsync().ConfigureAwait(false);
      try
      {
          return await Task.Run(() => RenderCore(document)).ConfigureAwait(false);
      }
      finally
      {
          Gate.Release();
      }
  }

  private static byte[] RenderCore(Document document)
  {
      PdfDocumentRenderer renderer = new() { Document = document };
      renderer.RenderDocument();
      using MemoryStream stream = new();
      renderer.Save(stream, false);
      return stream.ToArray();
  }
  ```
- **`internal static class GermanFormat`** with a private `CultureInfo Culture` for `de-DE`:
  - `Number(int)` formats with `N0`, `Time(DateTimeOffset)` with `dd.MM.yyyy HH:mm`, both with `Culture`; `Total(int rolls)` returns `Gesamt: 1 Rolle` for 1, otherwise `Gesamt: {Number(rolls)} Rollen`.
  - `TResult Run<TResult>(Func<TResult> action)` sets `CultureInfo.CurrentCulture` **and** `CultureInfo.CurrentUICulture` to `Culture`, runs the action and restores both in `finally`.
- **`internal static class DocumentLayout`**, the common appearance:
  - `Document CreateDocument(string title)`: sets `Info.Title`; style `Normal` is Arial 10; `Heading1` is bold 16 with 2 pt after; `Heading2` is bold 12 with 12 pt before and 4 pt after; both headings have `ParagraphFormat.KeepWithNext`.
  - `Section AddPage(Document document, string title, string? subtitle = null)`: new section with its own page setup (critical code), the footer `Seite {page} von {pages}`, centered, from `AddText`, `AddPageField()`, `AddText`, `AddNumPagesField()`, then the title as `Heading1` and the subtitle, if any, as a normal paragraph.
  - `Table AddTable(Section section, string heading, params (string Title, double Width)[] columns)`: heading as `Heading2` with `MakeBreakable`, then a table with borders of 0.5, top and bottom padding of 1 mm and the columns with their widths in centimeters. The first column is aligned left, the others right. The first row holds the titles, bold on `Colors.LightGray`, with `HeadingFormat = true`, which repeats it on every page.
  - `Row AddRow(Table table, params string[] texts)`: one paragraph per text, through `MakeBreakable`; further cells stay empty.
  - `void AddTotal(Section section, string total)`: bold paragraph with 12 pt before.
- **Critical code of `DocumentLayout`:**
  ```csharp
  section.PageSetup = document.DefaultPageSetup.Clone();
  section.PageSetup.PageFormat = PageFormat.A4;
  section.PageSetup.Orientation = Orientation.Portrait;
  section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(2);
  section.PageSetup.TopMargin = section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
  section.PageSetup.FooterDistance = Unit.FromCentimeter(1);
  ```
  ```csharp
  // Even the widest letters of a word of this length fit into the narrowest column with names.
  private const int MaxUnbrokenLength = 20;

  private const string BreakOpportunity = "\u200B";

  // The library breaks lines only at blanks and would let a longer word run into the next column.
  private static string MakeBreakable(string text)
      => string.Join(' ', text.Split(' ').Select(word => word.Length > MaxUnbrokenLength ? string.Join(BreakOpportunity, word.EnumerateRunes()) : word));
  ```
  Runes instead of characters, because a break inside a surrogate pair would destroy the symbol, for example an emoji.
- **`FoilListDocument.Create`** runs completely inside `GermanFormat.Run`. Title `Inventurliste` if `forCounting`, otherwise `Folienbestand`; subtitle `Stand: {GermanFormat.Time(created)}`; one table per category, categories sorted with `ReadySpoolSorter.CategorySorter`, foils with `NameSorter`; at the end the total of `Amount`. Columns: `Name` 11, `Anzahl` 3, `Benötigt` 3; for counting `Name` 8.5, `Anzahl` 2.5, `Benötigt` 2.5, `Gezählt` 3.5. `NeedAmount == SpoolAmount.NotSet` is shown as `–` (en dash), everything else as a number, also 0. For counting, each foil row gets `HeightRule = RowHeightRule.AtLeast`, `Height` 0.9 cm and `VerticalAlignment.Center`.
- **`OrderDocument.Create`** runs completely inside `GermanFormat.Run`. Orders are sorted by `Time` descending; each gets its own `AddPage` with the title `Bestellung vom {time}`, where time is `TimeZoneInfo.ConvertTime(order.Time, timeZone)`; one table per category with `Name` 14 and `Menge` 3, sorted like the foil lists; at the end the total of the order. The document title is `Bestellung` for one order, otherwise `Bestellungen`.
- **Do not:** use `SectionPagesField` or set `StartingNumber`, which would count per order; use a soft hyphen for wrapping, which would print a hyphen that is not part of the name; use `NeedAmount > 0` for the dash, which would hide the 0; return a lazy sequence from `GermanFormat.Run`.
- **Run:** `dotnet build CelloManager.slnx`, then the test program of `CelloManager.Core.Tests`
- **Expected:** 337 tests, 9 failed: exactly those of `DocumentManagerTests`.

### [ ] Step 3: Implement the manager

- **Files:** `Src/CelloManager.Core/Logic/Foil/Documents/DocumentManager.cs` (replace the stub, constructor stays), `Src/CelloManager.Core/Logic/LogicModule.cs` (modify)
- **Read first:** `SpoolRepository.Read`, `SpoolRepository.LookUpOrder`, `OrderMailManager.CreateMail`
- **Change:**
  - `CreateStockList` and `CreateCountList` share one method: read all foils with `repository.Read((spools, _) => spools.ToArray())`; if there are none, reject with `Es gibt keine Folien.`; otherwise take `timeProvider.GetLocalNow()` **once** for heading and file name, build with `FoilListDocument.Create` and render.
  - `CreateOrders` reads all orders with `repository.Read((_, orders) => orders.ToArray())`; if there are none, it rejects with `Es gibt keine offenen Bestellungen.`
  - `CreateOrder` uses `LookUpOrder`; a missing order is rejected with `Die Bestellung ist nicht mehr offen. Sie wurde vermutlich bereits abgeschlossen.`
  - Both pass `timeProvider.LocalTimeZone` to `OrderDocument.Create`.
  - File names: `Folienbestand-`, `Inventurliste-`, `Bestellungen-` + `yyyy-MM-dd` of the local time of creation + `.pdf`; `Bestellung-` + `yyyy-MM-dd-HHmm` of the order time converted with `TimeZoneInfo.ConvertTime(time, timeProvider.LocalTimeZone)` + `.pdf`. Format with `CultureInfo.InvariantCulture`, because other calendars would change the year.
  - A rejection is `new ErrorMessage("PDF-Download", reason)`, logged as debug with `new EventId(8001, "PdfRejected")`. A created file is logged as information with `new EventId(8000, "PdfCreated")`, file name and size. Exceptions pass through.
  - `LogicModule`: `.AddSingleton<IDocumentManager, DocumentManager>()` after the line for `IOrderMailManager`.
- **Do not:** build or render inside the `Read` callback; it would block every booking meanwhile.
- **Run:** `dotnet build CelloManager.slnx`, then the test program of `CelloManager.Core.Tests`
- **Expected:** 337 passed. Api and UI acceptance tests still fail.

### [ ] Step 4: Connect server and client

- **Files:** `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Services/DocumentManagerApi.cs` (create), `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting/Program.cs` (modify); in `Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client/Core`: `IDocumentManagerApi.cs` (create), `DocumentManagerApi.cs` (replace the stub), `ClientCoreConfig.cs` (modify)
- **Follow the pattern in:** `OrderMailManagerApi.cs` in the host and in the client, `IOrderMailManagerApi.cs`
- **Change in the host:** base path `/api/document-manager` with `MapGet` for `/stock-list`, `/count-list`, `/order/{orderId}` (`[FromRoute] EntityId`) and `/orders`. Each calls the method of `IDocumentManager` with the same purpose and returns `Results<Ok<PdfFile>, UnprocessableEntity<ErrorMessage>>` through one shared method that takes the `Task<PdfFileResult>`. `Program.cs`: `DocumentManagerApi.RegisterEndpoints(app);` after `OrderMailManagerApi.RegisterEndpoints(app);`.
- **Change in the client:** `[RestApi] IDocumentManagerApi` with the same four `[Get]` routes, each returning `Task<PdfFile>`. The proxy `DocumentManagerApi(IDocumentManagerApi api)` turns status 422 into the `ErrorMessage` of the response, as `ReadError` in `OrderMailManagerApi` does, with the fallback name `PDF-Download`; every other exception passes. `ClientCoreConfig`: add `GetRestService<IDocumentManagerApi>(baseUri, "api/document-manager")` after the line for `IOrderMailManagerApi`. `IDocumentManager` is already registered there.
- **Run:** `dotnet build CelloManager.slnx`, then the test program of `CelloManager.UI.Hosting.Tests`
- **Expected:** 248 passed. UI acceptance tests still fail.

### [ ] Step 5: Add the card to the dashboard

- **Files:** in `Src/CelloManager.UI`: `ViewModels/Foil/PdfDownloadViewModel.cs`, `Components/Foil/PdfDownloadCard.razor` (create), `CelloManagerUI.cs`, `Pages/Dashboard.razor` (modify)
- **Read first:** `.claude/skills/flare-blazor/SKILL.md`, `ViewModels/Foil/DataTransferViewModel.cs` (`IsBusy`, `IsIdle`, `IFlareDownload`), `ViewModels/Foil/OrderMailViewModel.cs`, `Pages/Dashboard.razor`
- **`PdfDownloadViewModel(ErrorDispatcher, IDocumentManager, ISpoolManager, IOrderManager, IFlareDownload)`**, registered with `AddScoped` after `OrderMailSettingsViewModel`, so that dashboard and orders page share one instance:
  - `[ObservableAsProperty] bool HasFoils`: `ISpoolManager.Count` is greater than 0 (`NotSet` is -1), initially false.
  - `[ObservableAsProperty] int OpenOrderCount`: from `IOrderManager.Orders` with `ToCollection()` and its count, initially 0.
  - `[Reactive] bool IsBusy` with a private setter.
  - Commands `DownloadStockList`, `DownloadCountList` (enabled if not busy and `HasFoils`), `DownloadOrders` (enabled if not busy and `OpenOrderCount > 0`), `DownloadOrder(EntityId orderId)` (enabled if not busy). All four are disposed with the view model and call one shared method:
- **Critical code:**
  ```csharp
  // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
  private async Task Download(Func<Task<PdfFileResult>> create)
  {
      // A second click can arrive before the buttons are shown as locked.
      if(IsBusy)
      {
          return;
      }

      IsBusy = true;
      try
      {
          switch (await create().ConfigureAwait(true))
          {
              case PdfFile file:
                  await _download.DownloadBytesAsync(file.Name, file.Content, "application/pdf").ConfigureAwait(true);
                  break;
              case ErrorMessage error:
                  ErrorDispatcher.Send(error);
                  break;
          }
      }
      catch (Exception error)
      {
          ErrorDispatcher.Send(error);
      }
      finally
      {
          IsBusy = false;
      }
  }
  ```
- **`PdfDownloadCard`** inherits `ReactiveInjectableComponentBase<PdfDownloadViewModel>`: a `FlareCard` like the existing one (`Elevation="1"`, `CardVariant.Elevated`) with `FlareCardHeader Title="PDF-Download"`, in `FlareCardContent` the text `Offene Bestellungen: ` with `OpenOrderCount`, and in `FlareCardActions` a `<FlareStack Gap="FlareSpacing.Small" Align="FlareAlignItems.Stretch">` with the buttons `Bestandsliste`, `Inventurliste` and `Bestellungen` below each other (`ButtonVariant.Tonal`, through `CommandHelper`).
- **`Dashboard.razor`:** `<PdfDownloadCard/>` after the existing `</FlareCard>`, inside the same `FlareStack`. This stack additionally gets `Align="FlareAlignItems.Start"`, so that both cards start at the same height. The existing card stays first and unchanged.
- **Do not:** show a success message, or inject `PdfDownloadViewModel` into `DashboardViewModel`.
- **Run:** `dotnet build CelloManager.slnx`, then the test program of `CelloManager.UI.Tests`
- **Expected:** build without `RZ10012`; 282 tests, 5 failed: `AllButtonsAreLockedWhileAFileIsCreated` (twice), `AllOrdersAreOfferedOnlyWithAnOpenOrder`, `ButtonOnTheCardSavesItsOrder`, `ReasonForAMissingFileIsReported`.

### [ ] Step 6: Add the buttons to the orders page

- **Files:** `Src/CelloManager.UI/ViewModels/Foil/OrdersViewModel.cs`, `Src/CelloManager.UI/Pages/Orders.razor` (modify)
- **Change in `OrdersViewModel`:** a further constructor parameter `PdfDownloadViewModel pdfDownload` after `orderMail`, exposed as `public PdfDownloadViewModel PdfDownload { get; }` with a comment that the dashboard shares it, so that all buttons for PDFs are locked together. Do not dispose it here.
- **Change in `Orders.razor`:**
  - In the first `FlareStack Row`, after the button `Eigene Bestellung`: if `ViewModel.Orders.Count > 0`, the button `Alle als PDF` (`ButtonVariant.Outlined`, `ViewModel.PdfDownload.DownloadOrdersCommand`). The stack additionally gets `Wrap`.
  - In `FlareCardActions`, after the button `E-Mail`: the button `PDF` (`ButtonVariant.Text`, `AriaLabel="@($"{order.Title} als PDF herunterladen")"`, `ViewModel.PdfDownload.DownloadOrderCommand`, `CommandParameter="order.Order.Id"`).
- **Follow the pattern in:** the button `E-Mail` in the same file
- **Run:** `dotnet build CelloManager.slnx`, then the test program of `CelloManager.UI.Tests`
- **Expected:** 282 passed.

### [ ] Step 7: Update the documentation

- **Files:** `CHANGELOG.md`, `docs/features/orders.md`, `docs/features/app-layout.md` (German), `AGENTS.md`, `docs/service-specification.md` (English); all modify
- **Change:**
  - `CHANGELOG.md`, section `Unveröffentlicht`, `### Neu`: one further entry: the new dashboard card „PDF-Download“ saves the foil stock, a count list for the inventory and all open orders as PDF; on the page „Bestellungen“ „PDF“ saves a single order and „Alle als PDF“ all of them.
  - `docs/features/orders.md`: extend the sentence `Der Button „E-Mail“ auf der Karte ist in [Bestell-E-Mail](order-mail.md) beschrieben.` by the buttons „PDF“ and „Alle als PDF“, which `[PDF-Download](pdf-download.md)` describes.
  - `docs/features/app-layout.md`: after the paragraph that starts with `Das Dashboard zeigt eine Karte mit der Anzahl der Folien`, a sentence that a second card offers lists and orders as PDF, with a link to `pdf-download.md`.
  - `AGENTS.md`: add `/api/document-manager` to the list of the paths that the host exposes, after `/api/order-mail-manager`.
  - `docs/service-specification.md`: add `8000 PDF documents` to the used `EventId` ranges, after `7000 automatic update`.
- **Do not:** change `docs/features/pdf-download.md` or any requirement number.
- **Run:** `git diff --stat -- docs CHANGELOG.md AGENTS.md`
- **Expected:** exactly these five files.

### [ ] Step 8: Verify everything

- **Files:** none
- **Run:** `dotnet build CelloManager.slnx`, the four test programs, `git grep -n "NotImplementedException" -- Src/CelloManager.Core/Logic Src/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Client`, `git grep -n "QuestPDF" -- Src`, `git diff --stat 697b45e50a75102f7c4a2a731eb534cace0fb13b -- "Src/*Tests/*"` and `git status --short`
- **Expected:** build without errors and without `RZ10012`; 40, 337, 282 and 248 passed; neither `git grep` prints anything; no test file has changed; only files from the scope and this plan have changed.

## UI checks for phase 7

Start the host only with `--DatabaseDirectory=C:\Temp\cello`. The implementer reports these as open.

1. Dashboard, wide window: the PDF card stands beside the foil card, both start at the same height. Narrow window (about 400 pixels): it is below, nothing is cut.
2. Without foils and orders all three buttons are locked and the card shows "Offene Bestellungen: 0". After creating a foil and placing an order in another tab, the buttons unlock and the number changes without reloading.
3. Each button of the dashboard and of the orders page saves a file with the expected name, on the first visit (user interface on the server) and after a reload (WebAssembly), and once through a non-`localhost` HTTP address.
4. The buttons can be reached and triggered with the keyboard.
5. Open the files: column headings repeat on the second page of a long list, "Seite x von y" is right over several orders, a name of 100 letters without blanks wraps inside its column, the count list has room for writing.
6. Two tabs: complete an order in one tab while the other still shows it (for example with a paused connection), then "PDF": the message of the specification appears.
7. **Not possible for an agent:** printing on paper and filling in the count list by hand.

## Handover

Leave all changes uncommitted, report the changed files, the result of every check, deviations and the open UI checks, and stop. The reviewer completes the change as described in phases 6 to 8 of [Workflow.md](../../Workflow.md), sets the status of `docs/features/pdf-download.md` to `implemented` and commits with:

```text
Add PDF downloads of the foil stock and of open orders

A new service creates the files on the server with PDFsharp/MigraDoc: a
stock list, a count list for the inventory, one order or all open orders.
The dashboard has a new card for them, the orders page a button per order
and one for all. The unused reference to QuestPDF is removed.

Co-Authored-By: <implementing model> <noreply@anthropic.com>
```

## Completion checklist

- [ ] R1, R2 and the error cases of the user interface: `PdfDownloadTests`
- [ ] R3 to R5: `FoilListDocumentTests`
- [ ] R6, R7: `OrderDocumentTests`
- [ ] R8: `FoilListDocumentTests`, `OrderDocumentTests`, UI check 5
- [ ] R9 to R11, simultaneous requests: `DocumentManagerTests`
- [ ] Transport: `PdfFileSerializationTests`, `DocumentApiTests`
- [ ] All existing tests still pass, protected test files unchanged
- [ ] UI checks 1 to 6 (reviewer), 7 reported as not checked
