---
name: flare-blazor
description: Build and change CelloManager UI with the Flare.Blazor component library (FlareStack, FlareCard, FlareButton, FlareTextField, FlareDataGrid, FlareDialog, snackbars, themes, icons). Use whenever a task creates, edits, reviews or debugs .razor files or view models in Src/CelloManager.UI or the hosting client, mentions a Flare component, theme, palette or icon, or needs a component parameter looked up - even if the user only says "page", "dialog", "table" or "layout". Flare is young and changes fast, so do not write its API from memory.
---

# Flare.Blazor in CelloManager

Checked against Flare **0.75.0** (`Src/CelloManager.UI/CelloManager.UI.csproj`). If the project references another version, look parameters up as described below instead of trusting this skill.

`AGENTS.md` ("UI development", "Deployment constraints") applies first. This skill adds what is specific to Flare.

## Look up, do not guess

Razor compiles an unknown parameter without an error: most components forward unmatched attributes to the HTML element, so a misspelled or invented parameter silently does nothing. Check every parameter that is not already used in this repository or listed in [references/api.md](references/api.md).

1. **Existing usage**: search `Src/CelloManager.UI` for the component.
2. **[references/api.md](references/api.md)**: common components, enums, icons and services.
3. **Full generated reference** for exactly this version, with types and defaults; the name is lower case:

   ```bash
   curl -sf https://raw.githubusercontent.com/jrfrigat/Flare/v0.75.0/docs/api/components/flare-components-flaredatagrid.md
   ```

   Enums are in `docs/api/enums/`, the index is `docs/api/README.md`, guides are in `docs/en/` and examples in `samples/Flare.Gallery/Pages/`.
4. **Offline**: XML docs in `~/.nuget/packages/flare.components/0.75.0/lib/net11.0/Flare.Components.xml` (also `flare.abstractions`, `flare.icons`). Search for `P:Flare.Components.FlareButton.`; the file is over 1 MB, so never read it whole. Inherited parameters are listed under their base class.

Context7 does not have this library.

### Errors in the official agent guide

`docs/en/ai-agents.md` and `llms.txt` contradict the real API in 0.75.0. The generated reference is right:

| The guide says | Correct |
| --- | --- |
| There is no `FlareIconButton` | It exists; use it for icon-only buttons |
| `<FlareButton Icon="delete">` | `FlareButton` has no `Icon`; use the `LeadingIcon` / `TrailingIcon` fragments |
| Icons by name string | Typed members only: `FlareIcons.Delete` |
| `<FlareDataGrid Filterable Sortable Pageable>` | `Filterable` and `Sortable` belong to `FlareColumn`; paging is `PageSize` |
| `Field="@nameof(Person.Name)"` | `Field` is a function: `Field="@(p => p.Name)"` |

## Project setup (already done)

| What | Where |
| --- | --- |
| `AddFlare`, default theme and palette, extra themes | `UITheming.cs` in the hosting client |
| `flare-bootstrap.js`, `flare-components.css`, splash | `Components/App.razor` in the host and `wwwroot/index.html` in the hosting client (offline shell) |
| `<FlareThemeProvider>` | `Routes.razor` in the hosting client |
| Dialog, snackbar and message box providers | `MainLayout.razor`; add each only once |
| `@using Flare.Components`, `Flare.Abstractions`, `Flare.Abstractions.Tokens` | `_Imports.razor` |

- Icons need an extra `@using Flare.Icons` in the file.
- `data-default-theme` and `data-default-palette` in `App.razor` and `index.html` must name the IDs of the defaults in `UITheming.cs`, otherwise the first visit starts in the wrong colors. Change both together. Saved choices in `localStorage` (`flare-theme`, `flare-palette`, `flare-mode`) take precedence, so clear them when testing defaults.
- Flare theme CSS is loaded by the provider; do not link it by hand.

## Patterns for this repository

Views bind to a ReactiveUI view model. Flare's own samples use `@code` blocks, `EditForm` and injected services in the page; translate them to the patterns here.

**Command button.** `CommandHelper` supplies the click handler and the disabled state:

```razor
<CommandHelper Command="@ViewModel.SaveCommand" Context="cParam">
    <FlareButton Variant="ButtonVariant.Filled" OnClick="cParam.OnExecute" Disabled="cParam.IsDisabled">Speichern</FlareButton>
</CommandHelper>
```

**Icon button.** Always set `AriaLabel`; `Tooltip` is the native title:

```razor
<FlareIconButton Icon="FlareIcons.Delete" Tooltip="Löschen" AriaLabel="Folie löschen"
                 OnClick="cParam.OnExecute" Disabled="cParam.IsDisabled"/>
```

**Field.** Validation lives in the view model and arrives as `ErrorText`. Without `Immediate` the value only changes on blur, so commands would enable late:

```razor
<FlareTextField Label="Name" Required Immediate @bind-Value="ViewModel.Name" ErrorText="@ViewModel.NameError"/>
<FlareNumericField TValue="int?" Label="Anzahl" Required Immediate @bind-Value="ViewModel.Amount" ErrorText="@ViewModel.AmountError"/>
```

Use a nullable `TValue` so that an empty field is not silently `0`.

**Dialog.** Bind `Visible` to the view model and put the buttons into `ActionsContent`. See the delete dialog in `Components/Foil/FoilEditorPanel.razor`. Setting `Visible` to `false` from the view model bypasses `BeforeClose` and close guards.

**Notification.** `ISnackbarService.Show(text, SnackbarSeverity.Success)`. Errors go through `ErrorDispatcher`; `MainLayout` already shows them as snackbars, so do not show them twice.

**Table.** Declare columns inside `<Columns>`; filter, sort and group preparation still belongs in the view model unless the user controls it in the grid:

```razor
<FlareDataGrid Items="ViewModel.Foils" PageSize="25">
    <Columns>
        <FlareColumn Title="Name" Field="@(f => f.Name)" Sortable Filterable/>
        <FlareColumn Title="Anzahl" Field="@(f => f.Amount)" Align="ColumnAlign.End" Sortable/>
    </Columns>
</FlareDataGrid>
```

**Tabs.** Without `Lazy` all panels stay mounted and keep unsaved input; with `Lazy` a switch destroys the panel. Give tabs a stable `Key` when binding `ActiveKey`.

## Layout without CSS

- `FlareStack` is a column by default; add `Row` and `Wrap` for rows. Spacing comes from `Gap`, `Padding` and `Margin*` with `FlareSpacing`; for a raw length set the parameter to `FlareSpacing.Custom` and use the matching `...Value` parameter.
- Containers accept `Width`, `MaxWidth`, `Height`, `Overflow`, `FlexGrow`, `Background` and more, so check these before writing `Style` or CSS. Colors come from `FlareColor` roles, never from hex values, because users can switch theme and dark mode.
- `FillHeight` works only if **every** container up to one with a definite height sets it. One missing link collapses the chain without a warning. `MainLayout` breaks it on purpose, so that its paper grows with long pages: inside a page use an explicit `Height` instead.
- A large `FlareDataGrid` that fills its parent needs an explicit `Virtual="true"`; it only virtualizes by itself above 500 rows with an explicit `Height` or `FillHeight`. In-memory rows are measured and may differ in height; `VirtualMode="VirtualizationMode.Virtualize"` is the escape hatch if scrolling misbehaves.

## Traps

- **English texts.** Flare ships English and Russian only. Set visible defaults in German yourself, for example `ConfirmAsync("Löschen?", "…", "Löschen", "Abbrechen")`. For the built-in texts of grids and pickers, see `docs/en/localization.md` (`IStringLocalizer<FlareStrings>`).
- **Intranet.** The built-in icons are inline SVG and need no network. Do not add `.Symbols` icon packages or other web fonts. The Material themes already request Roboto from Google Fonts; a client without internet falls back to another font.
- **No `SelectAllOnFocus`.** It calls `select()` from .NET. On the server renderer the call arrives late and takes the focus back from the next field, without end if two such fields are near each other. Use `InputAttributes="FieldAttributes.SelectOnFocus"`, which selects in the browser.
- **Insecure context.** Test clipboard, notification and similar components through a non-`localhost` HTTP address.
- **More packages.** Canvas (`FlareCanvasDataGrid`), Gantt, Scheduler, Kanban, Carousel, Query, RichTextEditor, Media, QrCode, Barcode, Transfer and others are separate `Flare.Components.*` packages. If one is missing, the tag renders as unknown HTML with warning RZ10012. Keep all Flare packages on the same version.

## Verify

1. Build the hosting project and look for `RZ10012` (unknown component). The build does not find wrong parameters; compare those with the reference.
2. Component tests use bUnit; run them with `dotnet run --project Src/CelloManager.UI.Tests`. Set `JSInterop.Mode = JSRuntimeMode.Loose` and register `AddFlare` with a theme; `EditorTestContext.cs` shows the setup.

## After a Flare update

Read `CHANGELOG.md` between the versions (minor versions contain breaking changes), recheck [references/api.md](references/api.md) and the table of guide errors, then change the version numbers in this skill. Also check whether `FlareLayout` still needs the workaround in `SequentialFlareLayout`: put `FlareLayout` back into `MainLayout.razor` and run `ResponsiveLayoutTests`.
